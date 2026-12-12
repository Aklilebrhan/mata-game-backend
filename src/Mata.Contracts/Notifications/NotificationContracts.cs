using System;

namespace Mata.Contracts.Notifications
{
    public enum NotificationType
    {
        FriendRequest = 0,
        FriendAccepted = 1,
        DirectMessage = 2,
        CommunityInvite = 3,
        SessionInvite = 4,
        TradeOffer = 5,
        QuestCompleted = 6,
        CampusAlert = 7,
        ModerationWarning = 8,
        SystemAnnouncement = 9
    }

    public sealed class NotificationDto
    {
        public Guid Id { get; set; }
        public NotificationType Type { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public string? PayloadJson { get; set; }
        public bool IsRead { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset? ReadAt { get; set; }
    }

    public sealed class NotificationPreferencesDto
    {
        public bool EnableInGameToasts { get; set; } = true;
        public bool EnableFriendAlerts { get; set; } = true;
        public bool EnableChatAlerts { get; set; } = true;
        public bool EnableEconomyAlerts { get; set; } = true;
        public bool EnableCampusEvents { get; set; } = true;
        public DateTimeOffset? MuteAllUntil { get; set; }
    }
}
