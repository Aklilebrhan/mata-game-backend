using System;
using System.Collections.Generic;

namespace Mata.Contracts.World
{
    public enum DistrictArea
    {
        AratKilo = 0,
        AmistKilo = 1,
        SidistKilo = 2,
        Surrounding = 3
    }

    public enum ZoneType
    {
        Campus = 0,
        Street = 1,
        Commercial = 2,
        Dormitory = 3,
        Transit = 4
    }

    public enum NpcRole
    {
        Vendor = 0,
        Professor = 1,
        QuestGiver = 2,
        TransitDriver = 3,
        CampusGuard = 4,
        Barista = 5,
        Librarian = 6,
        Pedestrian = 7
    }

    public enum NpcInteractionAction
    {
        Talk = 0,
        AcceptQuest = 1,
        CompleteQuest = 2,
        WorkShift = 3,
        StudySession = 4,
        RideTransit = 5,
        BrowseShop = 6
    }

    public enum QuestStatus
    {
        Active = 0,
        Completed = 1,
        Abandoned = 2
    }

    public sealed class WorldZoneDto
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public DistrictArea DistrictArea { get; set; }
        public ZoneType ZoneType { get; set; }
        public string Description { get; set; } = string.Empty;
        public float DefaultSpawnX { get; set; }
        public float DefaultSpawnY { get; set; }
        public float DefaultSpawnZ { get; set; }
        public bool IsSafeZone { get; set; }
        public int ActivePlayers { get; set; }
    }

    public sealed class WorldLandmarkDto
    {
        public Guid Id { get; set; }
        public string ZoneId { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public float PosX { get; set; }
        public float PosY { get; set; }
        public float PosZ { get; set; }
        public float InteractionRadius { get; set; }
        public List<string> AvailableActions { get; set; } = new List<string>();
    }

    public sealed class NpcDto
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public NpcRole Role { get; set; }
        public string ZoneId { get; set; } = string.Empty;
        public float PosX { get; set; }
        public float PosY { get; set; }
        public float PosZ { get; set; }
        public string GreetingLine { get; set; } = string.Empty;
        public string CurrentScheduleActivity { get; set; } = "Available";
        public string PrefabKey { get; set; } = string.Empty;
    }

    public sealed class NpcInteractionRequest
    {
        public NpcInteractionAction Action { get; set; } = NpcInteractionAction.Talk;
        public Guid? QuestId { get; set; }
        public string? TargetZoneId { get; set; } // Used for RideTransit (4 Kilo <-> 5 Kilo <-> 6 Kilo)
        public Guid? SessionId { get; set; }
        public float PlayerPosX { get; set; }
        public float PlayerPosY { get; set; }
        public float PlayerPosZ { get; set; }
    }

    public sealed class NpcInteractionResponse
    {
        public Guid NpcId { get; set; }
        public string NpcName { get; set; } = string.Empty;
        public NpcInteractionAction Action { get; set; }
        public string DialogueText { get; set; } = string.Empty;
        public long CreditsDelta { get; set; }
        public long ExperienceAwarded { get; set; }
        public int ReputationDelta { get; set; }
        public string? TeleportedToZoneId { get; set; }
        public float? TeleportedX { get; set; }
        public float? TeleportedY { get; set; }
        public float? TeleportedZ { get; set; }
        public PlayerQuestDto? UpdatedQuest { get; set; }
    }

    public sealed class QuestDto
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string ZoneId { get; set; } = string.Empty;
        public Guid? GiverNpcId { get; set; }
        public long RewardCredits { get; set; }
        public long RewardXp { get; set; }
        public int RewardReputation { get; set; }
        public int RequiredLevel { get; set; }
        public bool IsRepeatable { get; set; }
    }

    public sealed class PlayerQuestDto
    {
        public Guid PlayerQuestId { get; set; }
        public Guid QuestId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public QuestStatus Status { get; set; }
        public int Progress { get; set; }
        public int TargetCount { get; set; }
        public DateTimeOffset AcceptedAt { get; set; }
        public DateTimeOffset? CompletedAt { get; set; }
    }
}
