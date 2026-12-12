using Mata.Contracts.Notifications;

namespace Mata.Domain.Entities.Notifications;

public sealed class Notification
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RecipientPlayerId { get; set; }
    public NotificationType Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string? PayloadJson { get; set; }
    public bool IsRead { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ReadAt { get; set; }
}

public sealed class NotificationPreference
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PlayerId { get; set; }
    public bool EnableInGameToasts { get; set; } = true;
    public bool EnableFriendAlerts { get; set; } = true;
    public bool EnableChatAlerts { get; set; } = true;
    public bool EnableEconomyAlerts { get; set; } = true;
    public bool EnableCampusEvents { get; set; } = true;
    public DateTimeOffset? MuteAllUntil { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
