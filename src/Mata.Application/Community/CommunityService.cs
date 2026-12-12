using Mata.Application.Abstractions.Persistence;
using Mata.Application.Abstractions.Realtime;
using Mata.Application.Notifications;
using Mata.Contracts.Common;
using Mata.Contracts.Community;
using Mata.Contracts.Notifications;
using Mata.Domain.Entities.Community;
using Mata.Domain.Entities.Social;
using Mata.Shared;
using Microsoft.EntityFrameworkCore;

namespace Mata.Application.Community;

public interface ICommunityService
{
    Task<Result<CommunityDto>> CreateCommunityAsync(Guid creatorPlayerId, CreateCommunityRequest request, CancellationToken ct = default);
    Task<PagedResult<CommunityDto>> ListCommunitiesAsync(string? query, CommunityCategory? category, string? zoneId, int page, int pageSize, CancellationToken ct = default);
    Task<Result> JoinCommunityAsync(Guid playerId, Guid communityId, CancellationToken ct = default);
    Task<Result> LeaveCommunityAsync(Guid playerId, Guid communityId, CancellationToken ct = default);
    Task<IReadOnlyList<CommunityMemberDto>> GetMembersAsync(Guid communityId, CancellationToken ct = default);
    Task<Result<ChatChannelDto>> GetOrCreateZoneChannelAsync(string zoneId, CancellationToken ct = default);
    Task<Result<ChatMessageDto>> SendDirectMessageAsync(Guid senderAccountId, Guid senderPlayerId, SendDirectMessageRequest request, CancellationToken ct = default);
    Task<Result<ChatMessageDto>> SendChannelMessageAsync(Guid senderAccountId, Guid senderPlayerId, Guid channelId, SendChannelMessageRequest request, CancellationToken ct = default);
    Task<Result<PagedResult<ChatMessageDto>>> GetChannelMessagesAsync(Guid viewerPlayerId, Guid channelId, int page, int pageSize, CancellationToken ct = default);
}

public sealed class CommunityService(
    IMataDbContext db,
    IRealtimeNotifier realtime,
    INotificationService notifications,
    IMataMetrics metrics,
    IClock clock) : ICommunityService
{
    public async Task<Result<CommunityDto>> CreateCommunityAsync(
        Guid creatorPlayerId,
        CreateCommunityRequest request,
        CancellationToken ct = default)
    {
        var name = request.Name.Trim();
        if (name.Length < 3 || name.Length > 48)
            return AppError.Validation("community.invalid_name", "Community name must be between 3 and 48 characters.");

        var slug = GenerateSlug(name);
        if (await db.Communities.AnyAsync(c => c.Slug == slug, ct))
            slug = $"{slug}-{SecurityHelpers.GenerateNumericCode(4)}";

        var now = clock.UtcNow;
        var community = new CommunityGroup
        {
            Slug = slug,
            Name = name,
            Description = request.Description.Trim(),
            Category = request.Category,
            HomeZoneId = string.IsNullOrWhiteSpace(request.HomeZoneId) ? CampusWorldConstants.Zones.FourKiloCncs : request.HomeZoneId,
            Visibility = request.Visibility,
            OwnerId = creatorPlayerId,
            MemberCount = 1,
            MaxMembers = Math.Clamp(request.MaxMembers, 5, 500),
            BadgeIconKey = string.IsNullOrWhiteSpace(request.BadgeIconKey) ? "badge_club_default" : request.BadgeIconKey,
            CreatedAt = now
        };

        var member = new CommunityMember
        {
            CommunityId = community.Id,
            PlayerId = creatorPlayerId,
            Role = CommunityRole.Owner,
            JoinedAt = now
        };

        var channel = new ChatChannel
        {
            Type = ChatChannelType.Community,
            Name = $"{name} General",
            CommunityId = community.Id,
            CreatedAt = now
        };

        db.Communities.Add(community);
        db.CommunityMembers.Add(member);
        db.ChatChannels.Add(channel);
        await db.SaveChangesAsync(ct);

        return ToDto(community, channel.Id);
    }

    public async Task<PagedResult<CommunityDto>> ListCommunitiesAsync(
        string? query,
        CommunityCategory? category,
        string? zoneId,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var dbQuery = db.Communities
            .AsNoTracking()
            .Include(c => c.Channels)
            .Where(c => c.Visibility != CommunityVisibility.Private);

        if (!string.IsNullOrWhiteSpace(query))
        {
            var q = query.Trim().ToLower();
            dbQuery = dbQuery.Where(c => c.Name.ToLower().Contains(q) || c.Description.ToLower().Contains(q));
        }

        if (category.HasValue)
            dbQuery = dbQuery.Where(c => c.Category == category.Value);

        if (!string.IsNullOrWhiteSpace(zoneId))
            dbQuery = dbQuery.Where(c => c.HomeZoneId == zoneId);

        var total = await dbQuery.CountAsync(ct);
        var items = await dbQuery
            .OrderByDescending(c => c.MemberCount)
            .ThenBy(c => c.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<CommunityDto>
        {
            Items = items.Select(c => ToDto(c, c.Channels.FirstOrDefault()?.Id ?? Guid.Empty)).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }

    public async Task<Result> JoinCommunityAsync(Guid playerId, Guid communityId, CancellationToken ct = default)
    {
        var community = await db.Communities.FirstOrDefaultAsync(c => c.Id == communityId, ct);
        if (community is null)
            return Result.Failure(AppError.NotFound("community.not_found", "Community not found."));

        if (community.Visibility == CommunityVisibility.Private)
            return Result.Failure(AppError.Forbidden("community.private", "This community is invite-only."));

        var already = await db.CommunityMembers.AnyAsync(m => m.CommunityId == communityId && m.PlayerId == playerId, ct);
        if (already)
            return Result.Failure(AppError.Conflict("community.already_member", "You are already a member of this community."));

        if (community.MemberCount >= community.MaxMembers)
            return Result.Failure(AppError.Conflict("community.full", "This community has reached its member limit."));

        db.CommunityMembers.Add(new CommunityMember
        {
            CommunityId = communityId,
            PlayerId = playerId,
            Role = CommunityRole.Member,
            JoinedAt = clock.UtcNow
        });
        community.MemberCount++;

        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Result> LeaveCommunityAsync(Guid playerId, Guid communityId, CancellationToken ct = default)
    {
        var community = await db.Communities.FirstOrDefaultAsync(c => c.Id == communityId, ct);
        if (community is null)
            return Result.Failure(AppError.NotFound("community.not_found", "Community not found."));

        var member = await db.CommunityMembers.FirstOrDefaultAsync(m => m.CommunityId == communityId && m.PlayerId == playerId, ct);
        if (member is null)
            return Result.Failure(AppError.NotFound("community.not_member", "You are not a member of this community."));

        if (member.Role == CommunityRole.Owner && community.MemberCount > 1)
            return Result.Failure(AppError.Validation("community.owner_cannot_leave", "Community owner cannot leave while other members remain."));

        db.CommunityMembers.Remove(member);
        if (community.MemberCount > 0) community.MemberCount--;
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<IReadOnlyList<CommunityMemberDto>> GetMembersAsync(Guid communityId, CancellationToken ct = default)
    {
        var members = await db.CommunityMembers.AsNoTracking()
            .Where(m => m.CommunityId == communityId)
            .OrderByDescending(m => m.Role)
            .ThenBy(m => m.JoinedAt)
            .ToListAsync(ct);

        var ids = members.Select(m => m.PlayerId).Distinct().ToList();
        var names = await db.PlayerProfiles.AsNoTracking()
            .Where(p => ids.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.DisplayName, ct);

        return members.Select(m => new CommunityMemberDto
        {
            PlayerId = m.PlayerId,
            DisplayName = names.TryGetValue(m.PlayerId, out var name) ? name : "Student",
            Role = m.Role,
            JoinedAt = m.JoinedAt
        }).ToList();
    }

    public async Task<Result<ChatChannelDto>> GetOrCreateZoneChannelAsync(string zoneId, CancellationToken ct = default)
    {
        var zone = await db.WorldZones.AsNoTracking().FirstOrDefaultAsync(z => z.Id == zoneId, ct);
        if (zone is null)
            return AppError.NotFound("community.zone_not_found", $"Zone '{zoneId}' not found.");

        var channel = await db.ChatChannels
            .FirstOrDefaultAsync(c => c.Type == ChatChannelType.ZoneProximity && c.ZoneId == zoneId, ct);

        if (channel is null)
        {
            channel = new ChatChannel
            {
                Type = ChatChannelType.ZoneProximity,
                Name = $"{zone.Name} Local Chat",
                ZoneId = zoneId,
                CreatedAt = clock.UtcNow
            };
            db.ChatChannels.Add(channel);
            await db.SaveChangesAsync(ct);
        }

        return new ChatChannelDto
        {
            Id = channel.Id,
            Type = channel.Type,
            Name = channel.Name,
            ZoneId = channel.ZoneId,
            CreatedAt = channel.CreatedAt
        };
    }

    public async Task<Result<ChatMessageDto>> SendDirectMessageAsync(
        Guid senderAccountId,
        Guid senderPlayerId,
        SendDirectMessageRequest request,
        CancellationToken ct = default)
    {
        if (senderPlayerId == request.RecipientPlayerId)
            return AppError.Validation("chat.self_dm", "Cannot direct message yourself.");

        var muteCheck = await EnsureNotMutedAndCleanTextAsync(senderAccountId, request.Content, ct);
        if (muteCheck.IsFailure)
            return muteCheck.Error!;

        var blocked = await db.PlayerBlocks.AsNoTracking().AnyAsync(b =>
            (b.BlockerId == request.RecipientPlayerId && b.BlockedId == senderPlayerId) ||
            (b.BlockerId == senderPlayerId && b.BlockedId == request.RecipientPlayerId), ct);

        if (blocked)
            return AppError.Forbidden("chat.blocked", "Direct messages are blocked between these players.");

        var recipient = await db.PlayerProfiles.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == request.RecipientPlayerId, ct);
        if (recipient is null)
            return AppError.NotFound("chat.recipient_not_found", "Recipient player not found.");

        var pairKey = Friendship.BuildPairKey(senderPlayerId, request.RecipientPlayerId);
        var channel = await db.ChatChannels
            .FirstOrDefaultAsync(c => c.Type == ChatChannelType.Direct && c.DirectPairKey == pairKey, ct);

        var now = clock.UtcNow;
        if (channel is null)
        {
            channel = new ChatChannel
            {
                Type = ChatChannelType.Direct,
                Name = "Direct Message",
                DirectPairKey = pairKey,
                CreatedAt = now
            };
            db.ChatChannels.Add(channel);
            await db.SaveChangesAsync(ct);
        }

        var senderProfile = await db.PlayerProfiles.AsNoTracking().FirstAsync(p => p.Id == senderPlayerId, ct);
        var msg = new ChatMessage
        {
            ChannelId = channel.Id,
            SenderId = senderPlayerId,
            SenderDisplayName = senderProfile.DisplayName,
            Content = request.Content.Trim(),
            MessageType = request.MessageType,
            CreatedAt = now
        };

        db.ChatMessages.Add(msg);
        await db.SaveChangesAsync(ct);

        var dto = ToMessageDto(msg);
        await realtime.SendDirectChatMessageAsync(request.RecipientPlayerId, dto, ct);
        await realtime.SendChatMessageAsync(channel.Id, dto, ct);

        await notifications.DispatchAsync(
            request.RecipientPlayerId,
            NotificationType.DirectMessage,
            $"Message from {senderProfile.DisplayName}",
            dto.Content.Length > 80 ? dto.Content[..80] + "..." : dto.Content,
            $"{{\"channelId\":\"{channel.Id}\",\"senderId\":\"{senderPlayerId}\"}}",
            ct);

        metrics.RecordChatMessage();
        return dto;
    }

    public async Task<Result<ChatMessageDto>> SendChannelMessageAsync(
        Guid senderAccountId,
        Guid senderPlayerId,
        Guid channelId,
        SendChannelMessageRequest request,
        CancellationToken ct = default)
    {
        var muteCheck = await EnsureNotMutedAndCleanTextAsync(senderAccountId, request.Content, ct);
        if (muteCheck.IsFailure)
            return muteCheck.Error!;

        var channel = await db.ChatChannels.AsNoTracking().FirstOrDefaultAsync(c => c.Id == channelId, ct);
        if (channel is null)
            return AppError.NotFound("chat.channel_not_found", "Chat channel not found.");

        if (channel.Type == ChatChannelType.Community && channel.CommunityId.HasValue)
        {
            var member = await db.CommunityMembers.AsNoTracking()
                .FirstOrDefaultAsync(m => m.CommunityId == channel.CommunityId.Value && m.PlayerId == senderPlayerId, ct);
            if (member is null)
                return AppError.Forbidden("chat.not_community_member", "Join the community before posting in this channel.");
            if (member.MutedUntil.HasValue && member.MutedUntil.Value > clock.UtcNow)
                return AppError.Forbidden("chat.community_muted", "You are muted in this community.");
        }

        var senderProfile = await db.PlayerProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.Id == senderPlayerId, ct);
        if (senderProfile is null)
            return AppError.NotFound("chat.sender_not_found", "Sender profile not found.");

        var msg = new ChatMessage
        {
            ChannelId = channelId,
            SenderId = senderPlayerId,
            SenderDisplayName = senderProfile.DisplayName,
            Content = request.Content.Trim(),
            MessageType = request.MessageType,
            ReplyToMessageId = request.ReplyToMessageId,
            CreatedAt = clock.UtcNow
        };

        db.ChatMessages.Add(msg);
        await db.SaveChangesAsync(ct);

        var dto = ToMessageDto(msg);
        await realtime.SendChatMessageAsync(channelId, dto, ct);
        metrics.RecordChatMessage();
        return dto;
    }

    public async Task<Result<PagedResult<ChatMessageDto>>> GetChannelMessagesAsync(
        Guid viewerPlayerId,
        Guid channelId,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var channel = await db.ChatChannels.AsNoTracking().FirstOrDefaultAsync(c => c.Id == channelId, ct);
        if (channel is null)
            return AppError.NotFound("chat.channel_not_found", "Chat channel not found.");

        if (channel.Type == ChatChannelType.Direct && channel.DirectPairKey is not null)
        {
            if (!channel.DirectPairKey.Contains(viewerPlayerId.ToString("N"), StringComparison.OrdinalIgnoreCase))
                return AppError.Forbidden("chat.forbidden", "You do not have access to this direct conversation.");
        }

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.ChatMessages.AsNoTracking()
            .Where(m => m.ChannelId == channelId && !m.IsDeleted);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(m => m.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(m => ToMessageDto(m))
            .ToListAsync(ct);

        items.Reverse(); // chronological inside page
        return new PagedResult<ChatMessageDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }

    private async Task<Result> EnsureNotMutedAndCleanTextAsync(Guid senderAccountId, string content, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(content) || content.Trim().Length > 1000)
            return Result.Failure(AppError.Validation("chat.invalid_message", "Message must be between 1 and 1000 characters."));

        var account = await db.Accounts.AsNoTracking().FirstOrDefaultAsync(a => a.Id == senderAccountId, ct);
        if (account is not null && account.MutedUntil.HasValue && account.MutedUntil.Value > clock.UtcNow)
            return Result.Failure(AppError.Forbidden("chat.account_muted", $"Your chat privileges are muted until {account.MutedUntil:O}."));

        var terms = await db.BannedTerms.AsNoTracking().Select(t => t.Term).ToListAsync(ct);
        var lower = content.ToLowerInvariant();
        if (terms.Any(term => !string.IsNullOrWhiteSpace(term) && lower.Contains(term.ToLowerInvariant())))
            return Result.Failure(AppError.Validation("chat.banned_content", "Message contains prohibited language."));

        return Result.Success();
    }

    private static string GenerateSlug(string name) =>
        new(name.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray());

    private static CommunityDto ToDto(CommunityGroup c, Guid defaultChannelId) => new()
    {
        Id = c.Id,
        Slug = c.Slug,
        Name = c.Name,
        Description = c.Description,
        Category = c.Category,
        HomeZoneId = c.HomeZoneId,
        Visibility = c.Visibility,
        OwnerId = c.OwnerId,
        MemberCount = c.MemberCount,
        MaxMembers = c.MaxMembers,
        DefaultChannelId = defaultChannelId,
        BadgeIconKey = c.BadgeIconKey,
        CreatedAt = c.CreatedAt
    };

    private static ChatMessageDto ToMessageDto(ChatMessage m) => new()
    {
        Id = m.Id,
        ChannelId = m.ChannelId,
        SenderId = m.SenderId,
        SenderDisplayName = m.SenderDisplayName,
        Content = m.Content,
        MessageType = m.MessageType,
        ReplyToMessageId = m.ReplyToMessageId,
        CreatedAt = m.CreatedAt
    };
}
