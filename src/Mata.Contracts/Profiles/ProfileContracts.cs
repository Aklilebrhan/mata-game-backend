using System;
using Mata.Contracts.Accounts;

namespace Mata.Contracts.Profiles
{
    public sealed class PrivacySettingsDto
    {
        public bool ShowOnlineStatus { get; set; } = true;
        public bool AllowFriendRequests { get; set; } = true;
        public bool ShowLocationToFriends { get; set; } = true;
        public bool AllowDirectMessagesFromNonFriends { get; set; } = true;
    }

    public sealed class PlayerProfileDto
    {
        public Guid PlayerId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string Bio { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
        public int AcademicYear { get; set; }
        public CampusAffiliation CampusAffiliation { get; set; }
        public bool UniversityVerified { get; set; }
        public int Level { get; set; }
        public long ExperiencePoints { get; set; }
        public int ReputationScore { get; set; }
        public string AcademicStanding { get; set; } = "Freshman";
        public string HomeZoneId { get; set; } = "4kilo-cncs";
        public string CurrentTitle { get; set; } = "Campus Explorer";
        public int QuestsCompleted { get; set; }
        public int GigsCompleted { get; set; }
        public double DistanceTraveledMeters { get; set; }
        public PrivacySettingsDto Privacy { get; set; } = new PrivacySettingsDto();
        public bool IsOnline { get; set; }
        public string? CurrentZoneId { get; set; }
    }

    public sealed class UpdatePlayerProfileRequest
    {
        public string? DisplayName { get; set; }
        public string? Bio { get; set; }
        public string? Department { get; set; }
        public int? AcademicYear { get; set; }
        public string? HomeZoneId { get; set; }
        public string? CurrentTitle { get; set; }
        public PrivacySettingsDto? Privacy { get; set; }
    }

    public sealed class LeaderboardEntryDto
    {
        public int Rank { get; set; }
        public Guid PlayerId { get; set; }
        public string DisplayName { get; set; } = string.Empty;
        public int Level { get; set; }
        public long ExperiencePoints { get; set; }
        public int ReputationScore { get; set; }
        public CampusAffiliation CampusAffiliation { get; set; }
    }
}
