using Mata.Application.Abstractions.Caching;
using Mata.Application.Abstractions.Persistence;
using Mata.Application.Abstractions.Realtime;
using Mata.Application.Common;
using Mata.Contracts.Accounts;
using Mata.Contracts.Avatars;
using Mata.Contracts.Sessions;
using Mata.Contracts.Social;
using Mata.Contracts.WorldState;
using Mata.Domain.Entities.Sessions;
using Mata.Shared;
using Microsoft.EntityFrameworkCore;

namespace Mata.Application.Sessions;

public interface ISessionService
{
    Task<DedicatedServerHeartbeatResponse> ProcessServerHeartbeatAsync(DedicatedServerHeartbeatRequest request, CancellationToken ct = default);
    Task<Result<SessionSummaryDto>> CreateSessionAsync(Guid hostPlayerId, CreateSessionRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<SessionSummaryDto>> ListSessionsAsync(SessionMode? mode, string? worldShard, CancellationToken ct = default);
    Task<Result<JoinSessionResponse>> MatchmakeAsync(Guid accountId, Guid playerId, MatchmakeRequest request, CancellationToken ct = default);
    Task<Result<JoinSessionResponse>> JoinSessionAsync(Guid accountId, Guid playerId, Guid sessionId, string? preferredZoneId, CancellationToken ct = default);
    Task<ValidateJoinTicketResponse> ValidateJoinTicketAsync(ValidateJoinTicketRequest request, CancellationToken ct = default);
    Task<Result> HandlePlayerLeftAsync(Guid sessionId, PlayerLeaveSessionRequest request, CancellationToken ct = default);
}

public sealed class SessionService(
    IMataDbContext db,
    IRealTimeStateStore stateStore,
    IMataMetrics metrics,
    IClock clock) : ISessionService
{
    public async Task<DedicatedServerHeartbeatResponse> ProcessServerHeartbeatAsync(
        DedicatedServerHeartbeatRequest request,
        CancellationToken ct = default)
    {
        var now = clock.UtcNow;
        var key = request.ServerKey.Trim();
        var node = await db.DedicatedServerNodes.FirstOrDefaultAsync(n => n.ServerKey == key, ct);
        if (node is null)
        {
            node = new DedicatedServerNode
            {
                ServerKey = key,
                RegisteredAt = now
            };
            db.DedicatedServerNodes.Add(node);
        }

        node.Region = request.Region;
        node.ZoneScope = request.ZoneScope;
        node.PublicHost = request.PublicHost;
        node.UdpPort = request.UdpPort;
        node.Status = request.Status;
        node.CurrentPlayers = request.CurrentPlayers;
        node.MaxPlayers = request.MaxPlayers;
        node.ServerVersion = request.ServerVersion;
        node.LastHeartbeatAt = now;

        await db.SaveChangesAsync(ct);

        var kicks = await stateStore.DequeueServerKicksAsync(key, ct);
        return new DedicatedServerHeartbeatResponse
        {
            ServerNodeId = node.Id,
            ServerTimeUtc = now,
            KickPlayerIds = kicks.ToList()
        };
    }

    public async Task<Result<SessionSummaryDto>> CreateSessionAsync(
        Guid hostPlayerId,
        CreateSessionRequest request,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return AppError.Validation("session.invalid_name", "Session name is required.");

        var now = clock.UtcNow;
        var server = await PickHealthyServerNodeAsync(now, ct);
        var maxPlayers = Math.Clamp(request.MaxPlayers, 2, 256);

        var session = new MultiplayerSession
        {
            SessionCode = $"MATA-{SecurityHelpers.GenerateNumericCode(4)}",
            Name = request.Name.Trim(),
            WorldShard = string.IsNullOrWhiteSpace(request.WorldShard) ? "MainCampusDistrict" : request.WorldShard.Trim(),
            Mode = request.Mode,
            Visibility = request.Visibility,
            Status = SessionStatus.Open,
            ServerNodeId = server?.Id,
            HostPlayerId = hostPlayerId,
            MaxPlayers = maxPlayers,
            CurrentPlayerCount = 0,
            CreatedAt = now
        };

        db.MultiplayerSessions.Add(session);
        await db.SaveChangesAsync(ct);

        return ToSummaryDto(session, server);
    }

    public async Task<IReadOnlyList<SessionSummaryDto>> ListSessionsAsync(
        SessionMode? mode,
        string? worldShard,
        CancellationToken ct = default)
    {
        var query = db.MultiplayerSessions
            .AsNoTracking()
            .Include(s => s.ServerNode)
            .Where(s => s.Status != SessionStatus.Closed && s.Visibility == SessionVisibility.Public);

        if (mode.HasValue)
            query = query.Where(s => s.Mode == mode.Value);

        if (!string.IsNullOrWhiteSpace(worldShard))
            query = query.Where(s => s.WorldShard == worldShard);

        var sessions = await query
            .OrderByDescending(s => s.CurrentPlayerCount < s.MaxPlayers)
            .ThenByDescending(s => s.CurrentPlayerCount)
            .Take(50)
            .ToListAsync(ct);

        return sessions.Select(s => ToSummaryDto(s, s.ServerNode)).ToList();
    }

    public async Task<Result<JoinSessionResponse>> MatchmakeAsync(
        Guid accountId,
        Guid playerId,
        MatchmakeRequest request,
        CancellationToken ct = default)
    {
        var query = db.MultiplayerSessions
            .AsNoTracking()
            .Where(s =>
                s.Visibility == SessionVisibility.Public &&
                s.Status == SessionStatus.Open &&
                s.Mode == request.Mode &&
                s.CurrentPlayerCount < s.MaxPlayers);

        if (!string.IsNullOrWhiteSpace(request.PreferredWorldShard))
            query = query.Where(s => s.WorldShard == request.PreferredWorldShard);

        var candidate = await query
            .OrderByDescending(s => s.CurrentPlayerCount)
            .FirstOrDefaultAsync(ct);

        if (candidate is null)
        {
            var created = await CreateSessionAsync(playerId, new CreateSessionRequest
            {
                Name = $"4 Kilo - 6 Kilo {request.Mode} World",
                WorldShard = string.IsNullOrWhiteSpace(request.PreferredWorldShard) ? "MainCampusDistrict" : request.PreferredWorldShard,
                Mode = request.Mode,
                Visibility = SessionVisibility.Public,
                MaxPlayers = 64,
                PreferredZoneId = request.PreferredZoneId
            }, ct);

            if (created.IsFailure)
                return created.Error!;

            return await JoinSessionAsync(accountId, playerId, created.Value.SessionId, request.PreferredZoneId, ct);
        }

        return await JoinSessionAsync(accountId, playerId, candidate.Id, request.PreferredZoneId, ct);
    }

    public async Task<Result<JoinSessionResponse>> JoinSessionAsync(
        Guid accountId,
        Guid playerId,
        Guid sessionId,
        string? preferredZoneId,
        CancellationToken ct = default)
    {
        if (await stateStore.IsAccountBlockedAsync(accountId, ct))
            return AppError.Forbidden("session.account_blocked", "Your account is currently restricted from joining multiplayer sessions.");

        var account = await db.Accounts.AsNoTracking().FirstOrDefaultAsync(a => a.Id == accountId, ct);
        if (account is null || account.Status == AccountStatus.Banned || account.Status == AccountStatus.Suspended)
            return AppError.Forbidden("session.account_restricted", "Account cannot join sessions.");

        var session = await db.MultiplayerSessions
            .Include(s => s.ServerNode)
            .FirstOrDefaultAsync(s => s.Id == sessionId, ct);

        if (session is null || session.Status == SessionStatus.Closed)
            return AppError.NotFound("session.not_found", "Multiplayer session not found or already closed.");

        if (session.CurrentPlayerCount >= session.MaxPlayers || session.Status == SessionStatus.Full)
            return AppError.Conflict("session.full", "Multiplayer session is currently full.");

        if (session.Visibility == SessionVisibility.FriendsOnly && session.HostPlayerId.HasValue && session.HostPlayerId != playerId)
        {
            var pairKey = Domain.Entities.Social.Friendship.BuildPairKey(session.HostPlayerId.Value, playerId);
            var isFriend = await db.Friendships.AsNoTracking()
                .AnyAsync(f => f.NormalizedPairKey == pairKey && f.Status == FriendshipStatus.Accepted, ct);
            if (!isFriend)
                return AppError.Forbidden("session.friends_only", "This session is restricted to friends of the host.");
        }

        var checkpoint = await db.PlayerStateCheckpoints.AsNoTracking().FirstOrDefaultAsync(c => c.PlayerId == playerId, ct);
        var spawnZoneId = !string.IsNullOrWhiteSpace(preferredZoneId)
            ? preferredZoneId
            : (checkpoint?.LastZoneId ?? CampusWorldConstants.Zones.FourKiloSquare);

        var zone = await db.WorldZones.AsNoTracking().FirstOrDefaultAsync(z => z.Id == spawnZoneId, ct);
        var useCheckpointCoords = checkpoint is not null && checkpoint.LastZoneId == spawnZoneId;

        var spawnX = useCheckpointCoords ? checkpoint!.PosX : (zone?.DefaultSpawnX ?? 0f);
        var spawnY = useCheckpointCoords ? checkpoint!.PosY : (zone?.DefaultSpawnY ?? 0f);
        var spawnZ = useCheckpointCoords ? checkpoint!.PosZ : (zone?.DefaultSpawnZ ?? 0f);
        var spawnRotY = useCheckpointCoords ? checkpoint!.RotationY : 0f;

        var now = clock.UtcNow;
        var ticketId = $"tk_{SecurityHelpers.GenerateSecureToken(24)}";
        var expiresAt = now.AddSeconds(60);
        var serverKey = session.ServerNode?.ServerKey ?? "default-local-ngo";

        await stateStore.StoreJoinTicketAsync(
            new JoinTicketPayload(
                ticketId, accountId, playerId, session.Id, serverKey, expiresAt,
                zone?.Id ?? spawnZoneId, spawnX, spawnY, spawnZ, spawnRotY),
            TimeSpan.FromSeconds(60),
            ct);

        db.SessionParticipants.Add(new SessionParticipant
        {
            SessionId = session.Id,
            PlayerId = playerId,
            JoinTicketId = ticketId,
            IsConnected = false,
            JoinedAt = now
        });

        await db.SaveChangesAsync(ct);
        metrics.RecordJoinTicketIssued();

        return new JoinSessionResponse
        {
            SessionId = session.Id,
            SessionCode = session.SessionCode,
            ServerHost = session.ServerNode?.PublicHost ?? "127.0.0.1",
            UdpPort = session.ServerNode?.UdpPort ?? 7777,
            JoinTicket = ticketId,
            TicketExpiresAt = expiresAt,
            SpawnZoneId = zone?.Id ?? spawnZoneId,
            SpawnX = spawnX,
            SpawnY = spawnY,
            SpawnZ = spawnZ,
            SpawnRotY = spawnRotY
        };
    }

    public async Task<ValidateJoinTicketResponse> ValidateJoinTicketAsync(
        ValidateJoinTicketRequest request,
        CancellationToken ct = default)
    {
        var ticket = await stateStore.ConsumeJoinTicketAsync(request.JoinTicket, ct);
        var now = clock.UtcNow;

        if (ticket is null || ticket.ExpiresAt <= now || ticket.SessionId != request.SessionId)
        {
            metrics.RecordJoinTicketValidated(false);
            return new ValidateJoinTicketResponse { IsValid = false, RejectReason = "Invalid or expired join ticket." };
        }

        if (await stateStore.IsAccountBlockedAsync(ticket.AccountId, ct))
        {
            metrics.RecordJoinTicketValidated(false);
            return new ValidateJoinTicketResponse { IsValid = false, RejectReason = "Account is restricted." };
        }

        var profile = await db.PlayerProfiles
            .AsNoTracking()
            .Include(p => p.Account)
            .Include(p => p.AvatarCustomization)
            .Include(p => p.Wallet)
            .Include(p => p.StateCheckpoint)
            .FirstOrDefaultAsync(p => p.Id == ticket.PlayerId, ct);

        if (profile is null)
        {
            metrics.RecordJoinTicketValidated(false);
            return new ValidateJoinTicketResponse { IsValid = false, RejectReason = "Player profile missing." };
        }

        var equipped = await db.EquippedItems
            .AsNoTracking()
            .Include(e => e.ClothingItem)
            .Where(e => e.PlayerId == profile.Id)
            .ToListAsync(ct);

        var session = await db.MultiplayerSessions.FirstOrDefaultAsync(s => s.Id == ticket.SessionId, ct);
        if (session is not null)
        {
            session.CurrentPlayerCount++;
            if (session.CurrentPlayerCount >= session.MaxPlayers)
                session.Status = SessionStatus.Full;
        }

        var participant = await db.SessionParticipants
            .FirstOrDefaultAsync(p => p.JoinTicketId == ticket.TicketId, ct);
        if (participant is not null)
            participant.IsConnected = true;

        await db.SaveChangesAsync(ct);

        var cp = profile.StateCheckpoint;
        var spawnZoneId = ticket.SpawnZoneId;
        var spawnX = ticket.SpawnX;
        var spawnY = ticket.SpawnY;
        var spawnZ = ticket.SpawnZ;
        var spawnRotY = ticket.SpawnRotY;

        // Seed hot real-time state in Redis immediately upon NGO approval
        await stateStore.SetPlayerStateAsync(new PlayerRealTimeStateDto
        {
            PlayerId = profile.Id,
            SessionId = ticket.SessionId,
            DisplayName = profile.DisplayName,
            ZoneId = spawnZoneId,
            X = spawnX,
            Y = spawnY,
            Z = spawnZ,
            RotationY = spawnRotY,
            Health = cp?.Health ?? 100f,
            Energy = cp?.Energy ?? 100f,
            Hunger = cp?.Hunger ?? 100f,
            Mood = cp?.Mood ?? 100f,
            MovementState = MovementState.Idle,
            UpdatedAt = now
        }, TimeSpan.FromMinutes(5), ct);

        metrics.RecordJoinTicketValidated(true);

        return new ValidateJoinTicketResponse
        {
            IsValid = true,
            Player = new NetcodePlayerBootstrapDto
            {
                AccountId = ticket.AccountId,
                PlayerId = profile.Id,
                SessionId = ticket.SessionId,
                Profile = DomainMappers.ToProfileDto(profile, true, spawnZoneId),
                AvatarLoadout = new PlayerAvatarLoadoutDto
                {
                    Customization = profile.AvatarCustomization is not null
                        ? DomainMappers.ToAvatarDto(profile.AvatarCustomization)
                        : new AvatarCustomizationDto { PlayerId = profile.Id },
                    EquippedItems = equipped.Select(DomainMappers.ToEquippedDto).ToList()
                },
                CreditsBalance = profile.Wallet?.CreditsBalance ?? 0,
                TokensBalance = profile.Wallet?.TokensBalance ?? 0,
                SpawnZoneId = spawnZoneId,
                SpawnX = spawnX,
                SpawnY = spawnY,
                SpawnZ = spawnZ,
                SpawnRotY = spawnRotY
            }
        };
    }

    public async Task<Result> HandlePlayerLeftAsync(
        Guid sessionId,
        PlayerLeaveSessionRequest request,
        CancellationToken ct = default)
    {
        var now = clock.UtcNow;
        var participant = await db.SessionParticipants
            .Where(p => p.SessionId == sessionId && p.PlayerId == request.PlayerId && p.LeftAt == null)
            .OrderByDescending(p => p.JoinedAt)
            .FirstOrDefaultAsync(ct);

        if (participant is not null)
        {
            participant.IsConnected = false;
            participant.LeftAt = now;
            participant.DisconnectReason = request.Reason;
        }

        var session = await db.MultiplayerSessions.FirstOrDefaultAsync(s => s.Id == sessionId, ct);
        if (session is not null && session.CurrentPlayerCount > 0)
        {
            session.CurrentPlayerCount--;
            if (session.Status == SessionStatus.Full && session.CurrentPlayerCount < session.MaxPlayers)
                session.Status = SessionStatus.Open;
        }

        var checkpoint = await db.PlayerStateCheckpoints.FirstOrDefaultAsync(c => c.PlayerId == request.PlayerId, ct);
        if (checkpoint is not null)
        {
            checkpoint.LastZoneId = string.IsNullOrWhiteSpace(request.LastZoneId) ? checkpoint.LastZoneId : request.LastZoneId;
            checkpoint.PosX = request.PosX;
            checkpoint.PosY = request.PosY;
            checkpoint.PosZ = request.PosZ;
            checkpoint.RotationY = request.RotationY;
            checkpoint.Health = Math.Clamp(request.Health, 0f, 100f);
            checkpoint.Energy = Math.Clamp(request.Energy, 0f, 100f);
            checkpoint.Hunger = Math.Clamp(request.Hunger, 0f, 100f);
            checkpoint.SavedAt = now;
        }

        await db.SaveChangesAsync(ct);
        await stateStore.RemovePlayerStateAsync(request.PlayerId, sessionId, request.LastZoneId, ct);
        return Result.Success();
    }

    private async Task<DedicatedServerNode?> PickHealthyServerNodeAsync(DateTimeOffset now, CancellationToken ct)
    {
        var threshold = now.AddSeconds(-45);
        return await db.DedicatedServerNodes
            .Where(n => n.Status == ServerNodeStatus.Healthy && n.LastHeartbeatAt >= threshold && n.CurrentPlayers < n.MaxPlayers)
            .OrderBy(n => n.CurrentPlayers)
            .FirstOrDefaultAsync(ct)
            ?? await db.DedicatedServerNodes.OrderByDescending(n => n.LastHeartbeatAt).FirstOrDefaultAsync(ct);
    }

    private static SessionSummaryDto ToSummaryDto(MultiplayerSession s, DedicatedServerNode? node) => new()
    {
        SessionId = s.Id,
        SessionCode = s.SessionCode,
        Name = s.Name,
        WorldShard = s.WorldShard,
        Mode = s.Mode,
        Visibility = s.Visibility,
        Status = s.Status,
        CurrentPlayerCount = s.CurrentPlayerCount,
        MaxPlayers = s.MaxPlayers,
        ServerHost = node?.PublicHost ?? "127.0.0.1",
        UdpPort = node?.UdpPort ?? 7777,
        CreatedAt = s.CreatedAt
    };
}
