using System;
using System.Collections.Generic;

namespace Mata.Contracts.Community
{
    public enum CommunityCategory
    {
        Club = 0,
        StudyGroup = 1,
        Crew = 2,
        Department = 3,
        Dorm = 4
    }

    public enum CommunityVisibility
    {
        Public = 0,
        ApprovalRequired = 1,
        Private = 2
    }

    public enum CommunityRole
    {
        Member = 0,
        Officer = 1,
        Owner = 2
    }

    public enum ChatChannelType
    {
        Direct = 0,
        Community = 1,
        ZoneProximity = 2,
        SessionGlobal = 3
    }

    public enum ChatMessageType
    {
        Text = 0,
        System = 1,
        LocationPin = 2,
        TradeOffer = 3,
        Emote = 4
    }

    public sealed class CreateCommunityRequest
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public CommunityCategory Category { get; set; } = CommunityCategory.Club;
        public string HomeZoneId { get; set; } = "4kilo-cncs";
        public CommunityVisibility Visibility { get; set; } = CommunityVisibility.Public;
        public int MaxMembers { get; set; } = 100;
        public string BadgeIconKey { get; set; } = "badge_club_default";
    }

    public sealed class CommunityDto
    {
        public Guid Id { get; set; }
        public string Slug { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public CommunityCategory Category { get; set; }
        public string HomeZoneId { get; set; } = string.Empty;
        public CommunityVisibility Visibility { get; set; }
        public Guid OwnerId { get; set; }
        public int MemberCount { get; set; }
        public int MaxMembers { get; set; }
        public Guid DefaultChannelId { get; set; }
        public string BadgeIconKey { get; set; } = string.Empty;
        public DateTimeOffset CreatedAt { get; set; }
    }

    public sealed class CommunityMemberDto
    {
        public Guid PlayerId { get; set; }
        public string DisplayName { get; set; } = string.Empty;
        public CommunityRole Role { get; set; }
        public DateTimeOffset JoinedAt { get; set; }
    }

    public sealed class ChatChannelDto
    {
        public Guid Id { get; set; }
        public ChatChannelType Type { get; set; }
        public string Name { get; set; } = string.Empty;
        public Guid? CommunityId { get; set; }
        public string? ZoneId { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
    }

    public sealed class SendDirectMessageRequest
    {
        public Guid RecipientPlayerId { get; set; }
        public string Content { get; set; } = string.Empty;
        public ChatMessageType MessageType { get; set; } = ChatMessageType.Text;
    }

    public sealed class SendChannelMessageRequest
    {
        public string Content { get; set; } = string.Empty;
        public ChatMessageType MessageType { get; set; } = ChatMessageType.Text;
        public Guid? ReplyToMessageId { get; set; }
    }

    public sealed class ChatMessageDto
    {
        public Guid Id { get; set; }
        public Guid ChannelId { get; set; }
        public Guid SenderId { get; set; }
        public string SenderDisplayName { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public ChatMessageType MessageType { get; set; }
        public Guid? ReplyToMessageId { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
    }
}
