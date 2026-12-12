using System;

namespace Mata.Contracts.Social
{
    public enum FriendshipStatus
    {
        Pending = 0,
        Accepted = 1,
        Declined = 2
    }

    public sealed class SendFriendRequestDto
    {
        public Guid TargetPlayerId { get; set; }
    }

    public sealed class FriendDto
    {
        public Guid FriendshipId { get; set; }
        public Guid PlayerId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
        public int Level { get; set; }
        public bool IsOnline { get; set; }
        public string? CurrentZoneId { get; set; }
        public DateTimeOffset FriendsSince { get; set; }
    }

    public sealed class FriendRequestItemDto
    {
        public Guid FriendshipId { get; set; }
        public Guid RequesterId { get; set; }
        public Guid AddresseeId { get; set; }
        public string OtherUsername { get; set; } = string.Empty;
        public string OtherDisplayName { get; set; } = string.Empty;
        public FriendshipStatus Status { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
    }

    public sealed class BlockPlayerRequest
    {
        public Guid TargetPlayerId { get; set; }
        public string Reason { get; set; } = string.Empty;
    }

    public sealed class BlockedPlayerDto
    {
        public Guid PlayerId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
        public DateTimeOffset BlockedAt { get; set; }
    }
}
