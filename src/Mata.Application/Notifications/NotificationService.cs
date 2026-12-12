using Mata.Application.Abstractions.Persistence;
using Mata.Application.Abstractions.Realtime;
using Mata.Contracts.Common;
using Mata.Contracts.Notifications;
using Mata.Domain.Entities.Notifications;
using Mata.Shared;
using Microsoft.EntityFrameworkCore;

namespace Mata.Application.Notifications;

public interface INotificationService
{
    Task<NotificationDto?> DispatchAsync(
        Guid recipientPlayerId,
        NotificationType type,
        string title,
        string body,
        string? payloadJson = null,
        CancellationToken ct = default);

    Task<PagedResult<NotificationDto>> GetNotificationsAsync(Guid playerId, bool unreadOnly, int page, int pageSize, CancellationToken ct = default);
    Task<int> GetUnreadCountAsync(Guid playerId, CancellationToken ct = default);
    Task<Result> MarkAsReadAsync(Guid playerId, Guid notificationId, CancellationToken ct = default);
    Task<int> MarkAllAsReadAsync(Guid playerId, CancellationToken ct = default);
    Task<NotificationPreferencesDto> GetPreferencesAsync(Guid playerId, CancellationToken ct = default);
    Task<NotificationPreferencesDto> UpdatePreferencesAsync(Guid playerId, NotificationPreferencesDto request, CancellationToken ct = default);
}

public sealed class NotificationService(
    IMataDbContext db,
    IRealtimeNotifier realtime,
    IClock clock) : INotificationService
{
    public async Task<NotificationDto?> DispatchAsync(
        Guid recipientPlayerId,
        NotificationType type,
        string title,
        string body,
        string? payloadJson = null,
        CancellationToken ct = default)
    {
        var now = clock.UtcNow;
        var prefs = await db.NotificationPreferences.FirstOrDefaultAsync(p => p.PlayerId == recipientPlayerId, ct);
        if (prefs is not null)
        {
            if (prefs.MuteAllUntil.HasValue && prefs.MuteAllUntil.Value > now)
                return null;

            var allowed = type switch
            {
                NotificationType.FriendRequest or NotificationType.FriendAccepted => prefs.EnableFriendAlerts,
                NotificationType.DirectMessage or NotificationType.CommunityInvite => prefs.EnableChatAlerts,
                NotificationType.TradeOffer or NotificationType.QuestCompleted => prefs.EnableEconomyAlerts,
                NotificationType.CampusAlert => prefs.EnableCampusEvents,
                _ => true
            };
            if (!allowed)
                return null;
        }

        var entity = new Notification
        {
            RecipientPlayerId = recipientPlayerId,
            Type = type,
            Title = title,
            Body = body,
            PayloadJson = payloadJson,
            IsRead = false,
            CreatedAt = now
        };

        db.Notifications.Add(entity);
        await db.SaveChangesAsync(ct);

        var dto = ToDto(entity);
        await realtime.SendNotificationAsync(recipientPlayerId, dto, ct);
        return dto;
    }

    public async Task<PagedResult<NotificationDto>> GetNotificationsAsync(
        Guid playerId, bool unreadOnly, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.Notifications
            .AsNoTracking()
            .Where(n => n.RecipientPlayerId == playerId);

        if (unreadOnly)
            query = query.Where(n => !n.IsRead);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(n => n.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(n => ToDto(n))
            .ToListAsync(ct);

        return new PagedResult<NotificationDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }

    public Task<int> GetUnreadCountAsync(Guid playerId, CancellationToken ct = default) =>
        db.Notifications.AsNoTracking().CountAsync(n => n.RecipientPlayerId == playerId && !n.IsRead, ct);

    public async Task<Result> MarkAsReadAsync(Guid playerId, Guid notificationId, CancellationToken ct = default)
    {
        var item = await db.Notifications
            .FirstOrDefaultAsync(n => n.Id == notificationId && n.RecipientPlayerId == playerId, ct);
        if (item is null)
            return Result.Failure(AppError.NotFound("notifications.not_found", "Notification not found."));

        if (!item.IsRead)
        {
            item.IsRead = true;
            item.ReadAt = clock.UtcNow;
            await db.SaveChangesAsync(ct);
        }

        return Result.Success();
    }

    public async Task<int> MarkAllAsReadAsync(Guid playerId, CancellationToken ct = default)
    {
        var unread = await db.Notifications
            .Where(n => n.RecipientPlayerId == playerId && !n.IsRead)
            .ToListAsync(ct);
        var now = clock.UtcNow;
        foreach (var item in unread)
        {
            item.IsRead = true;
            item.ReadAt = now;
        }

        await db.SaveChangesAsync(ct);
        return unread.Count;
    }

    public async Task<NotificationPreferencesDto> GetPreferencesAsync(Guid playerId, CancellationToken ct = default)
    {
        var prefs = await db.NotificationPreferences.AsNoTracking().FirstOrDefaultAsync(p => p.PlayerId == playerId, ct);
        return prefs is null
            ? new NotificationPreferencesDto()
            : new NotificationPreferencesDto
            {
                EnableInGameToasts = prefs.EnableInGameToasts,
                EnableFriendAlerts = prefs.EnableFriendAlerts,
                EnableChatAlerts = prefs.EnableChatAlerts,
                EnableEconomyAlerts = prefs.EnableEconomyAlerts,
                EnableCampusEvents = prefs.EnableCampusEvents,
                MuteAllUntil = prefs.MuteAllUntil
            };
    }

    public async Task<NotificationPreferencesDto> UpdatePreferencesAsync(
        Guid playerId, NotificationPreferencesDto request, CancellationToken ct = default)
    {
        var prefs = await db.NotificationPreferences.FirstOrDefaultAsync(p => p.PlayerId == playerId, ct);
        if (prefs is null)
        {
            prefs = new NotificationPreference { PlayerId = playerId };
            db.NotificationPreferences.Add(prefs);
        }

        prefs.EnableInGameToasts = request.EnableInGameToasts;
        prefs.EnableFriendAlerts = request.EnableFriendAlerts;
        prefs.EnableChatAlerts = request.EnableChatAlerts;
        prefs.EnableEconomyAlerts = request.EnableEconomyAlerts;
        prefs.EnableCampusEvents = request.EnableCampusEvents;
        prefs.MuteAllUntil = request.MuteAllUntil;
        prefs.UpdatedAt = clock.UtcNow;

        await db.SaveChangesAsync(ct);
        return request;
    }

    private static NotificationDto ToDto(Notification n) => new()
    {
        Id = n.Id,
        Type = n.Type,
        Title = n.Title,
        Body = n.Body,
        PayloadJson = n.PayloadJson,
        IsRead = n.IsRead,
        CreatedAt = n.CreatedAt,
        ReadAt = n.ReadAt
    };
}
