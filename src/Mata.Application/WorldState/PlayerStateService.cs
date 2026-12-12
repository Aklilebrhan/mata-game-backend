using Mata.Application.Abstractions.Caching;
using Mata.Application.Abstractions.Persistence;
using Mata.Application.Abstractions.Realtime;
using Mata.Contracts.WorldState;
using Mata.Domain.Entities.Moderation;
using Mata.Shared;
using Microsoft.EntityFrameworkCore;

namespace Mata.Application.WorldState;

public interface IPlayerStateService
{
    Task<PlayerStateBatchUpdateResponse> IngestNetcodeBatchAsync(PlayerStateBatchUpdateRequest request, CancellationToken ct = default);
    Task<Result<PlayerRealTimeStateDto>> UpdateSelfStateAsync(Guid playerId, PlayerRealTimeStateDto state, CancellationToken ct = default);
    Task<PlayerRealTimeStateDto?> GetPlayerStateAsync(Guid playerId, CancellationToken ct = default);
    Task<NearbyPlayersResponse> GetNearbyPlayersAsync(Guid sessionId, float x, float z, float radiusMeters, CancellationToken ct = default);
    Task<IReadOnlyList<PlayerRealTimeStateDto>> GetZonePlayersAsync(string zoneId, Guid? sessionId, CancellationToken ct = default);
    Task<IReadOnlyList<ZonePopulationDto>> GetZonePopulationsAsync(CancellationToken ct = default);
}

public sealed class PlayerStateService(
    IMataDbContext db,
    IRealTimeStateStore stateStore,
    IRealtimeNotifier realtime,
    IMataMetrics metrics,
    IClock clock) : IPlayerStateService
{
    public async Task<PlayerStateBatchUpdateResponse> IngestNetcodeBatchAsync(
        PlayerStateBatchUpdateRequest request,
        CancellationToken ct = default)
    {
        var now = clock.UtcNow;
        var accepted = 0;
        var flaggedIds = new List<Guid>();
        var auditAdded = false;

        var existingStates = (await stateStore.GetPlayerStatesAsync(request.States.Select(s => s.PlayerId), ct))
            .ToDictionary(kv => kv.Key, kv => kv.Value);

        foreach (var incoming in request.States)
        {
            incoming.SessionId = request.SessionId;
            incoming.UpdatedAt = now;

            if (existingStates.TryGetValue(incoming.PlayerId, out var prev) &&
                IsMovementAnomaly(prev, incoming, now))
            {
                flaggedIds.Add(incoming.PlayerId);
                db.SecurityAuditLogs.Add(new SecurityAuditLog
                {
                    EventType = "AntiCheatSpeedAnomaly",
                    Severity = "Warning",
                    DetailsJson = $"{{\"playerId\":\"{incoming.PlayerId}\",\"fromZone\":\"{prev.ZoneId}\",\"toZone\":\"{incoming.ZoneId}\",\"serverKey\":\"{request.ServerKey}\"}}",
                    CreatedAt = now
                });
                auditAdded = true;
                continue;
            }

            await stateStore.SetPlayerStateAsync(incoming, TimeSpan.FromMinutes(3), ct);
            await realtime.BroadcastPlayerStateAsync(incoming, ct);
            existingStates[incoming.PlayerId] = incoming;
            accepted++;
        }

        if (auditAdded)
            await db.SaveChangesAsync(ct);

        metrics.RecordStateBatch(accepted, flaggedIds.Count);
        return new PlayerStateBatchUpdateResponse
        {
            AcceptedCount = accepted,
            FlaggedCount = flaggedIds.Count,
            FlaggedPlayerIds = flaggedIds
        };
    }

    public async Task<Result<PlayerRealTimeStateDto>> UpdateSelfStateAsync(
        Guid playerId,
        PlayerRealTimeStateDto state,
        CancellationToken ct = default)
    {
        var now = clock.UtcNow;
        state.PlayerId = playerId;
        state.UpdatedAt = now;

        var prev = await stateStore.GetPlayerStateAsync(playerId, ct);
        if (prev is not null && IsMovementAnomaly(prev, state, now))
        {
            db.SecurityAuditLogs.Add(new SecurityAuditLog
            {
                EventType = "AntiCheatSpeedAnomaly",
                Severity = "Warning",
                DetailsJson = $"{{\"playerId\":\"{playerId}\",\"source\":\"ClientSelfUpdate\"}}",
                CreatedAt = now
            });
            await db.SaveChangesAsync(ct);
            metrics.RecordStateBatch(0, 1);
            return AppError.Validation("state.movement_rejected", "Movement delta exceeded physical campus limits.");
        }

        await stateStore.SetPlayerStateAsync(state, TimeSpan.FromMinutes(3), ct);
        await realtime.BroadcastPlayerStateAsync(state, ct);
        metrics.RecordStateBatch(1, 0);
        return state;
    }

    public Task<PlayerRealTimeStateDto?> GetPlayerStateAsync(Guid playerId, CancellationToken ct = default) =>
        stateStore.GetPlayerStateAsync(playerId, ct);

    public async Task<NearbyPlayersResponse> GetNearbyPlayersAsync(
        Guid sessionId,
        float x,
        float z,
        float radiusMeters,
        CancellationToken ct = default)
    {
        radiusMeters = Math.Clamp(radiusMeters, 10f, 1000f);
        var nearby = await stateStore.GetNearbyPlayersAsync(sessionId, x, z, radiusMeters, ct);
        return new NearbyPlayersResponse
        {
            SessionId = sessionId,
            RadiusMeters = radiusMeters,
            Players = nearby.ToList()
        };
    }

    public Task<IReadOnlyList<PlayerRealTimeStateDto>> GetZonePlayersAsync(
        string zoneId,
        Guid? sessionId,
        CancellationToken ct = default) =>
        stateStore.GetZonePlayersAsync(zoneId, sessionId, ct);

    public async Task<IReadOnlyList<ZonePopulationDto>> GetZonePopulationsAsync(CancellationToken ct = default)
    {
        var zones = await db.WorldZones.AsNoTracking().ToListAsync(ct);
        var counts = await stateStore.GetZonePopulationsAsync(ct);

        return zones.Select(z => new ZonePopulationDto
        {
            ZoneId = z.Id,
            ZoneName = z.Name,
            ActivePlayers = counts.TryGetValue(z.Id, out var c) ? c : 0
        }).ToList();
    }

    public static bool IsMovementAnomaly(PlayerRealTimeStateDto prev, PlayerRealTimeStateDto next, DateTimeOffset now)
    {
        // Fast travel / transit transitions explicitly clear or mark RidingTransit
        if (next.MovementState == MovementState.RidingTransit || prev.MovementState == MovementState.RidingTransit)
            return false;

        var elapsedSeconds = Math.Max(0.1, (now - prev.UpdatedAt).TotalSeconds);
        if (elapsedSeconds > 30)
            return false; // Long gap / respawn

        var dx = next.X - prev.X;
        var dz = next.Z - prev.Z;
        var dist = MathF.Sqrt(dx * dx + dz * dz);

        var maxSpeed = (next.MovementState == MovementState.Driving || !string.IsNullOrWhiteSpace(next.VehicleId))
            ? CampusWorldConstants.MaxVehicleSpeedMetersPerSecond
            : CampusWorldConstants.MaxOnFootSpeedMetersPerSecond;

        var maxAllowed = (maxSpeed * (float)elapsedSeconds) + CampusWorldConstants.TeleportToleranceMeters;
        return dist > maxAllowed;
    }
}
