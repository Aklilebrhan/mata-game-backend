using Mata.Contracts.World;

namespace Mata.Domain.Entities.World;

public sealed class WorldZone
{
    public string Id { get; set; } = string.Empty; // e.g., 4kilo-square, 4kilo-cncs, 5kilo-aait, 6kilo-main
    public string Name { get; set; } = string.Empty;
    public DistrictArea DistrictArea { get; set; }
    public ZoneType ZoneType { get; set; }
    public string Description { get; set; } = string.Empty;
    public float BoundsMinX { get; set; }
    public float BoundsMinZ { get; set; }
    public float BoundsMaxX { get; set; }
    public float BoundsMaxZ { get; set; }
    public float DefaultSpawnX { get; set; }
    public float DefaultSpawnY { get; set; }
    public float DefaultSpawnZ { get; set; }
    public bool IsSafeZone { get; set; }

    public List<WorldLandmark> Landmarks { get; set; } = [];
    public List<NpcDefinition> Npcs { get; set; } = [];
}

public sealed class WorldLandmark
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string ZoneId { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public float PosX { get; set; }
    public float PosY { get; set; }
    public float PosZ { get; set; }
    public float InteractionRadius { get; set; } = 8f;
    public string AvailableActionsJson { get; set; } = "[]";

    public WorldZone Zone { get; set; } = null!;
}

public sealed class NpcDefinition
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public NpcRole Role { get; set; }
    public string ZoneId { get; set; } = string.Empty;
    public float DefaultPosX { get; set; }
    public float DefaultPosY { get; set; }
    public float DefaultPosZ { get; set; }
    public string PrefabKey { get; set; } = "npc_default";
    public string GreetingLine { get; set; } = string.Empty;
    public string DialogueJson { get; set; } = "{}";
    public string ScheduleJson { get; set; } = "[]";
    public long WorkShiftWageCredits { get; set; }
    public long WorkShiftXp { get; set; }

    public WorldZone Zone { get; set; } = null!;
}

public sealed class QuestDefinition
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string ZoneId { get; set; } = string.Empty;
    public Guid? GiverNpcId { get; set; }
    public int TargetCount { get; set; } = 1;
    public long RewardCredits { get; set; }
    public long RewardXp { get; set; }
    public int RewardReputation { get; set; }
    public int RequiredLevel { get; set; } = 1;
    public bool IsRepeatable { get; set; } = true;
}

public sealed class PlayerQuest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PlayerId { get; set; }
    public Guid QuestId { get; set; }
    public QuestStatus Status { get; set; } = QuestStatus.Active;
    public int Progress { get; set; }
    public DateTimeOffset AcceptedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }

    public QuestDefinition Quest { get; set; } = null!;
}

public sealed class WorldInteractionLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PlayerId { get; set; }
    public Guid? NpcId { get; set; }
    public string ZoneId { get; set; } = string.Empty;
    public NpcInteractionAction Action { get; set; }
    public long CreditsDelta { get; set; }
    public long XpAwarded { get; set; }
    public string Details { get; set; } = string.Empty;
    public DateTimeOffset OccurredAt { get; set; }
}
