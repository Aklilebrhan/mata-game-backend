using Mata.Contracts.Community;

namespace Mata.Domain.Entities.Community;

public sealed class CommunityGroup
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Slug { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public CommunityCategory Category { get; set; } = CommunityCategory.Club;
    public string HomeZoneId { get; set; } = "4kilo-cncs";
    public CommunityVisibility Visibility { get; set; } = CommunityVisibility.Public;
    public Guid OwnerId { get; set; }
    public int MemberCount { get; set; } = 1;
    public int MaxMembers { get; set; } = 100;
    public string BadgeIconKey { get; set; } = "badge_club_default";
    public DateTimeOffset CreatedAt { get; set; }

    public List<CommunityMember> Members { get; set; } = [];
    public List<ChatChannel> Channels { get; set; } = [];
}

public sealed class CommunityMember
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CommunityId { get; set; }
    public Guid PlayerId { get; set; }
    public CommunityRole Role { get; set; } = CommunityRole.Member;
    public DateTimeOffset JoinedAt { get; set; }
    public DateTimeOffset? MutedUntil { get; set; }

    public CommunityGroup Community { get; set; } = null!;
}

public sealed class ChatChannel
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public ChatChannelType Type { get; set; }
    public string Name { get; set; } = string.Empty;
    public Guid? CommunityId { get; set; }
    public Guid? SessionId { get; set; }
    public string? ZoneId { get; set; }
    public string? DirectPairKey { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public CommunityGroup? Community { get; set; }
    public List<ChatMessage> Messages { get; set; } = [];
}

public sealed class ChatMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ChannelId { get; set; }
    public Guid SenderId { get; set; }
    public string SenderDisplayName { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public ChatMessageType MessageType { get; set; } = ChatMessageType.Text;
    public Guid? ReplyToMessageId { get; set; }
    public bool IsDeleted { get; set; }
    public DateTimeOffset? EditedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public ChatChannel Channel { get; set; } = null!;
}
