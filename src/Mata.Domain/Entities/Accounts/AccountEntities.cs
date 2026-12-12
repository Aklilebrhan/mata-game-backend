using Mata.Contracts.Accounts;

namespace Mata.Domain.Entities.Accounts;

public sealed class Account
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Username { get; set; } = string.Empty;
    public string NormalizedUsername { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string NormalizedEmail { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public AccountRole Role { get; set; } = AccountRole.Player;
    public AccountStatus Status { get; set; } = AccountStatus.Active;
    public bool UniversityVerified { get; set; }
    public string? UniversityEmail { get; set; }
    public string? StudentIdNumber { get; set; }
    public CampusAffiliation CampusAffiliation { get; set; } = CampusAffiliation.FourKilo;
    public DateTimeOffset? MutedUntil { get; set; }
    public DateTimeOffset? SuspendedUntil { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? LastLoginAt { get; set; }

    public Profiles.PlayerProfile? Profile { get; set; }
    public List<RefreshToken> RefreshTokens { get; set; } = [];
    public List<UniversityVerificationRequest> VerificationRequests { get; set; } = [];
}

public sealed class RefreshToken
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AccountId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public string DeviceInfo { get; set; } = string.Empty;
    public string? IpAddress { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
    public string? ReplacedByTokenHash { get; set; }

    public Account Account { get; set; } = null!;

    public bool IsActive(DateTimeOffset now) => RevokedAt is null && ExpiresAt > now;
}

public sealed class UniversityVerificationRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AccountId { get; set; }
    public string UniversityEmail { get; set; } = string.Empty;
    public string StudentIdNumber { get; set; } = string.Empty;
    public string VerificationCodeHash { get; set; } = string.Empty;
    public bool IsVerified { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? VerifiedAt { get; set; }

    public Account Account { get; set; } = null!;
}
