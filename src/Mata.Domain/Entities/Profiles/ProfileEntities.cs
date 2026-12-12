using Mata.Domain.Entities.Accounts;
using Mata.Domain.Entities.Avatars;
using Mata.Domain.Entities.Economy;

namespace Mata.Domain.Entities.Profiles;

public sealed class PlayerProfile
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AccountId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string Bio { get; set; } = string.Empty;
    public string Department { get; set; } = "General Studies";
    public int AcademicYear { get; set; } = 1;
    public int Level { get; set; } = 1;
    public long ExperiencePoints { get; set; }
    public int ReputationScore { get; set; } = 100;
    public string AcademicStanding { get; set; } = "Freshman";
    public string HomeZoneId { get; set; } = "4kilo-cncs";
    public string CurrentTitle { get; set; } = "Campus Explorer";
    public int QuestsCompleted { get; set; }
    public int GigsCompleted { get; set; }
    public double DistanceTraveledMeters { get; set; }
    public string PrivacySettingsJson { get; set; } = "{}";
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public Account Account { get; set; } = null!;
    public AvatarCustomization? AvatarCustomization { get; set; }
    public PlayerWallet? Wallet { get; set; }
    public PlayerStateCheckpoint? StateCheckpoint { get; set; }
    public List<PlayerInventoryItem> InventoryItems { get; set; } = [];
    public List<EquippedItem> EquippedItems { get; set; } = [];

    public void AddExperience(long xp)
    {
        if (xp <= 0) return;
        ExperiencePoints += xp;
        // Progressive campus leveling curve: 1000 XP per level scaling mildly
        var computedLevel = 1 + (int)Math.Floor(Math.Sqrt(ExperiencePoints / 250.0));
        if (computedLevel > Level)
        {
            Level = computedLevel;
            AcademicStanding = Level switch
            {
                >= 20 => "Campus Legend",
                >= 15 => "Senior Fellow",
                >= 10 => "Honors Scholar",
                >= 5 => "Sophomore",
                _ => "Freshman"
            };
        }
    }
}

public sealed class PlayerStateCheckpoint
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PlayerId { get; set; }
    public string LastZoneId { get; set; } = "4kilo-square";
    public float PosX { get; set; }
    public float PosY { get; set; }
    public float PosZ { get; set; }
    public float RotationY { get; set; }
    public float Health { get; set; } = 100f;
    public float Energy { get; set; } = 100f;
    public float Hunger { get; set; } = 100f;
    public float Mood { get; set; } = 100f;
    public DateTimeOffset SavedAt { get; set; }

    public PlayerProfile Player { get; set; } = null!;
}
