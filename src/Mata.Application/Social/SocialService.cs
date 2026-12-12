using Mata.Application.Abstractions.Caching;
using Mata.Application.Abstractions.Persistence;
using Mata.Application.Common;
using Mata.Application.Notifications;
using Mata.Contracts.Notifications;
using Mata.Contracts.Social;
using Mata.Domain.Entities.Social;
using Mata.Shared;
using Microsoft.EntityFrameworkCore;

namespace Mata.Application.Social;

public interface ISocialService
{
    Task<Result<FriendRequestItemDto>> SendFriendRequestAsync(Guid requesterId, Guid targetPlayerId, CancellationToken ct = default);
    Task<Result<FriendRequestItemDto>> RespondFriendRequestAsync(Guid playerId, Guid friendshipId, bool accept, CancellationToken ct = default);
    Task<Result> RemoveFriendAsync(Guid playerId, Guid friendPlayerId, CancellationToken ct = default);
    Task<IReadOnlyList<FriendDto>> GetFriendsAsync(Guid playerId, CancellationToken ct = default);
    Task<IReadOnlyList<FriendRequestItemDto>> GetPendingRequestsAsync(Guid playerId, bool incoming, CancellationToken ct = default);
    Task<Result> BlockPlayerAsync(Guid blockerId, BlockPlayerRequest request, CancellationToken ct = default);
    Task<Result> UnblockPlayerAsync(Guid blockerId, Guid targetPlayerId, CancellationToken ct = default);
    Task<IReadOnlyList<BlockedPlayerDto>> GetBlockedPlayersAsync(Guid blockerId, CancellationToken ct = default);
    Task<Result> FollowPlayerAsync(Guid followerId, Guid followeeId, CancellationToken ct = default);
    Task<Result> UnfollowPlayerAsync(Guid followerId, Guid followeeId, CancellationToken ct = default);
}

public sealed class SocialService(
    IMataDbContext db,
    IRealTimeStateStore stateStore,
    INotificationService notifications,
    IClock clock) : ISocialService
{
    public async Task<Result<FriendRequestItemDto>> SendFriendRequestAsync(
        Guid requesterId,
        Guid targetPlayerId,
        CancellationToken ct = default)
    {
        if (requesterId == targetPlayerId)
            return AppError.Validation("social.self_request", "You cannot send a friend request to yourself.");

        var requester = await db.PlayerProfiles.AsNoTracking().Include(p => p.Account)
            .FirstOrDefaultAsync(p => p.Id == requesterId, ct);
        var target = await db.PlayerProfiles.AsNoTracking().Include(p => p.Account)
            .FirstOrDefaultAsync(p => p.Id == targetPlayerId, ct);

        if (requester is null || target is null)
            return AppError.NotFound("social.player_not_found", "Target player not found.");

        var isBlocked = await db.PlayerBlocks.AsNoTracking().AnyAsync(b =>
            (b.BlockerId == targetPlayerId && b.BlockedId == requesterId) ||
            (b.BlockerId == requesterId && b.BlockedId == targetPlayerId), ct);

        if (isBlocked)
            return AppError.Forbidden("social.blocked", "Cannot send friend request due to block settings.");

        var privacy = DomainMappers.ParsePrivacy(target.PrivacySettingsJson);
        if (!privacy.AllowFriendRequests)
            return AppError.Forbidden("social.requests_disabled", "This player has disabled incoming friend requests.");

        var pairKey = Friendship.BuildPairKey(requesterId, targetPlayerId);
        var existing = await db.Friendships.FirstOrDefaultAsync(f => f.NormalizedPairKey == pairKey, ct);
        var now = clock.UtcNow;

        if (existing is not null)
        {
            if (existing.Status == FriendshipStatus.Accepted)
                return AppError.Conflict("social.already_friends", "You are already friends with this player.");
            if (existing.Status == FriendshipStatus.Pending)
                return AppError.Conflict("social.request_pending", "A friend request is already pending between you.");

            // Re-open declined friendship as a fresh pending request
            existing.RequesterId = requesterId;
            existing.AddresseeId = targetPlayerId;
            existing.Status = FriendshipStatus.Pending;
            existing.CreatedAt = now;
            existing.RespondedAt = null;
        }
        else
        {
            existing = new Friendship
            {
                RequesterId = requesterId,
                AddresseeId = targetPlayerId,
                NormalizedPairKey = pairKey,
                Status = FriendshipStatus.Pending,
                CreatedAt = now
            };
            db.Friendships.Add(existing);
        }

        await db.SaveChangesAsync(ct);

        await notifications.DispatchAsync(
            targetPlayerId,
            NotificationType.FriendRequest,
            "New Campus Friend Request",
            $"{requester.DisplayName} wants to connect with you.",
            $"{{\"friendshipId\":\"{existing.Id}\",\"requesterId\":\"{requesterId}\"}}",
            ct);

        return new FriendRequestItemDto
        {
            FriendshipId = existing.Id,
            RequesterId = requesterId,
            AddresseeId = targetPlayerId,
            OtherUsername = target.Account.Username,
            OtherDisplayName = target.DisplayName,
            Status = existing.Status,
            CreatedAt = existing.CreatedAt
        };
    }

    public async Task<Result<FriendRequestItemDto>> RespondFriendRequestAsync(
        Guid playerId,
        Guid friendshipId,
        bool accept,
        CancellationToken ct = default)
    {
        var friendship = await db.Friendships.FirstOrDefaultAsync(f => f.Id == friendshipId, ct);
        if (friendship is null)
            return AppError.NotFound("social.request_not_found", "Friend request not found.");

        if (friendship.AddresseeId != playerId)
            return AppError.Forbidden("social.not_recipient", "Only the recipient can respond to this friend request.");

        if (friendship.Status != FriendshipStatus.Pending)
            return AppError.Conflict("social.already_responded", "This friend request has already been handled.");

        var now = clock.UtcNow;
        friendship.Status = accept ? FriendshipStatus.Accepted : FriendshipStatus.Declined;
        friendship.RespondedAt = now;

        await db.SaveChangesAsync(ct);

        var other = await db.PlayerProfiles.AsNoTracking().Include(p => p.Account)
            .FirstOrDefaultAsync(p => p.Id == friendship.RequesterId, ct);
        var self = await db.PlayerProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.Id == playerId, ct);

        if (accept && self is not null)
        {
            await notifications.DispatchAsync(
                friendship.RequesterId,
                NotificationType.FriendAccepted,
                "Friend Request Accepted",
                $"{self.DisplayName} accepted your friend request.",
                $"{{\"friendPlayerId\":\"{playerId}\"}}",
                ct);
        }

        return new FriendRequestItemDto
        {
            FriendshipId = friendship.Id,
            RequesterId = friendship.RequesterId,
            AddresseeId = friendship.AddresseeId,
            OtherUsername = other?.Account.Username ?? string.Empty,
            OtherDisplayName = other?.DisplayName ?? string.Empty,
            Status = friendship.Status,
            CreatedAt = friendship.CreatedAt
        };
    }

    public async Task<Result> RemoveFriendAsync(Guid playerId, Guid friendPlayerId, CancellationToken ct = default)
    {
        var pairKey = Friendship.BuildPairKey(playerId, friendPlayerId);
        var friendship = await db.Friendships.FirstOrDefaultAsync(f => f.NormalizedPairKey == pairKey, ct);
        if (friendship is null)
            return Result.Failure(AppError.NotFound("social.friendship_not_found", "Friendship not found."));

        db.Friendships.Remove(friendship);
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<IReadOnlyList<FriendDto>> GetFriendsAsync(Guid playerId, CancellationToken ct = default)
    {
        var friendships = await db.Friendships
            .AsNoTracking()
            .Where(f => f.Status == FriendshipStatus.Accepted && (f.RequesterId == playerId || f.AddresseeId == playerId))
            .ToListAsync(ct);

        var friendIds = friendships
            .Select(f => f.RequesterId == playerId ? f.AddresseeId : f.RequesterId)
            .Distinct()
            .ToList();

        if (friendIds.Count == 0)
            return [];

        var profiles = await db.PlayerProfiles
            .AsNoTracking()
            .Include(p => p.Account)
            .Where(p => friendIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        var states = await stateStore.GetPlayerStatesAsync(friendIds, ct);

        return friendships.Select(f =>
        {
            var fid = f.RequesterId == playerId ? f.AddresseeId : f.RequesterId;
            profiles.TryGetValue(fid, out var profile);
            states.TryGetValue(fid, out var st);
            var privacy = profile is not null ? DomainMappers.ParsePrivacy(profile.PrivacySettingsJson) : new();

            return new FriendDto
            {
                FriendshipId = f.Id,
                PlayerId = fid,
                Username = profile?.Account.Username ?? string.Empty,
                DisplayName = profile?.DisplayName ?? string.Empty,
                Department = profile?.Department ?? string.Empty,
                Level = profile?.Level ?? 1,
                IsOnline = privacy.ShowOnlineStatus && st is not null,
                CurrentZoneId = privacy.ShowOnlineStatus && privacy.ShowLocationToFriends ? st?.ZoneId : null,
                FriendsSince = f.RespondedAt ?? f.CreatedAt
            };
        }).OrderByDescending(x => x.IsOnline).ThenBy(x => x.DisplayName).ToList();
    }

    public async Task<IReadOnlyList<FriendRequestItemDto>> GetPendingRequestsAsync(
        Guid playerId,
        bool incoming,
        CancellationToken ct = default)
    {
        var rows = await db.Friendships
            .AsNoTracking()
            .Where(f => f.Status == FriendshipStatus.Pending &&
                        (incoming ? f.AddresseeId == playerId : f.RequesterId == playerId))
            .OrderByDescending(f => f.CreatedAt)
            .ToListAsync(ct);

        var otherIds = rows.Select(r => incoming ? r.RequesterId : r.AddresseeId).Distinct().ToList();
        var profiles = await db.PlayerProfiles
            .AsNoTracking()
            .Include(p => p.Account)
            .Where(p => otherIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        return rows.Select(r =>
        {
            var otherId = incoming ? r.RequesterId : r.AddresseeId;
            profiles.TryGetValue(otherId, out var p);
            return new FriendRequestItemDto
            {
                FriendshipId = r.Id,
                RequesterId = r.RequesterId,
                AddresseeId = r.AddresseeId,
                OtherUsername = p?.Account.Username ?? string.Empty,
                OtherDisplayName = p?.DisplayName ?? string.Empty,
                Status = r.Status,
                CreatedAt = r.CreatedAt
            };
        }).ToList();
    }

    public async Task<Result> BlockPlayerAsync(Guid blockerId, BlockPlayerRequest request, CancellationToken ct = default)
    {
        if (blockerId == request.TargetPlayerId)
            return Result.Failure(AppError.Validation("social.self_block", "You cannot block yourself."));

        var exists = await db.PlayerBlocks.AnyAsync(b => b.BlockerId == blockerId && b.BlockedId == request.TargetPlayerId, ct);
        if (!exists)
        {
            db.PlayerBlocks.Add(new PlayerBlock
            {
                BlockerId = blockerId,
                BlockedId = request.TargetPlayerId,
                Reason = request.Reason.Trim(),
                CreatedAt = clock.UtcNow
            });
        }

        // Sever friendship & follows automatically
        var pairKey = Friendship.BuildPairKey(blockerId, request.TargetPlayerId);
        var friendship = await db.Friendships.FirstOrDefaultAsync(f => f.NormalizedPairKey == pairKey, ct);
        if (friendship is not null)
            db.Friendships.Remove(friendship);

        var follows = await db.PlayerFollows
            .Where(f => (f.FollowerId == blockerId && f.FolloweeId == request.TargetPlayerId) ||
                        (f.FollowerId == request.TargetPlayerId && f.FolloweeId == blockerId))
            .ToListAsync(ct);
        db.PlayerFollows.RemoveRange(follows);

        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Result> UnblockPlayerAsync(Guid blockerId, Guid targetPlayerId, CancellationToken ct = default)
    {
        var block = await db.PlayerBlocks.FirstOrDefaultAsync(b => b.BlockerId == blockerId && b.BlockedId == targetPlayerId, ct);
        if (block is null)
            return Result.Failure(AppError.NotFound("social.block_not_found", "Block entry not found."));

        db.PlayerBlocks.Remove(block);
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<IReadOnlyList<BlockedPlayerDto>> GetBlockedPlayersAsync(Guid blockerId, CancellationToken ct = default)
    {
        var blocks = await db.PlayerBlocks.AsNoTracking()
            .Where(b => b.BlockerId == blockerId)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync(ct);

        var ids = blocks.Select(b => b.BlockedId).Distinct().ToList();
        var profiles = await db.PlayerProfiles.AsNoTracking().Include(p => p.Account)
            .Where(p => ids.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        return blocks.Select(b =>
        {
            profiles.TryGetValue(b.BlockedId, out var p);
            return new BlockedPlayerDto
            {
                PlayerId = b.BlockedId,
                Username = p?.Account.Username ?? string.Empty,
                DisplayName = p?.DisplayName ?? string.Empty,
                Reason = b.Reason,
                BlockedAt = b.CreatedAt
            };
        }).ToList();
    }

    public async Task<Result> FollowPlayerAsync(Guid followerId, Guid followeeId, CancellationToken ct = default)
    {
        if (followerId == followeeId)
            return Result.Failure(AppError.Validation("social.self_follow", "You cannot follow yourself."));

        var exists = await db.PlayerFollows.AnyAsync(f => f.FollowerId == followerId && f.FolloweeId == followeeId, ct);
        if (!exists)
        {
            db.PlayerFollows.Add(new PlayerFollow
            {
                FollowerId = followerId,
                FolloweeId = followeeId,
                CreatedAt = clock.UtcNow
            });
            await db.SaveChangesAsync(ct);
        }

        return Result.Success();
    }

    public async Task<Result> UnfollowPlayerAsync(Guid followerId, Guid followeeId, CancellationToken ct = default)
    {
        var follow = await db.PlayerFollows.FirstOrDefaultAsync(f => f.FollowerId == followerId && f.FolloweeId == followeeId, ct);
        if (follow is null)
            return Result.Failure(AppError.NotFound("social.follow_not_found", "Follow relationship not found."));

        db.PlayerFollows.Remove(follow);
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }
}
