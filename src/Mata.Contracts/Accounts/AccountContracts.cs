using System;

namespace Mata.Contracts.Accounts
{
    public enum AccountRole
    {
        Player = 0,
        Moderator = 1,
        Admin = 2
    }

    public enum AccountStatus
    {
        Active = 0,
        Suspended = 1,
        Banned = 2,
        PendingDeletion = 3
    }

    public enum CampusAffiliation
    {
        FourKilo = 0,
        FiveKilo = 1,
        SixKilo = 2,
        Alumni = 3,
        Community = 4
    }

    public sealed class RegisterAccountRequest
    {
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public CampusAffiliation CampusAffiliation { get; set; } = CampusAffiliation.FourKilo;
        public string Department { get; set; } = "General Studies";
    }

    public sealed class LoginRequest
    {
        public string Identifier { get; set; } = string.Empty; // username or email
        public string Password { get; set; } = string.Empty;
        public string DeviceInfo { get; set; } = "UnityClient";
    }

    public sealed class RefreshTokenRequest
    {
        public string RefreshToken { get; set; } = string.Empty;
        public string DeviceInfo { get; set; } = "UnityClient";
    }

    public sealed class LogoutRequest
    {
        public string RefreshToken { get; set; } = string.Empty;
    }

    public sealed class ChangePasswordRequest
    {
        public string CurrentPassword { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
    }

    public sealed class RequestUniversityVerificationRequest
    {
        public string UniversityEmail { get; set; } = string.Empty;
        public string StudentIdNumber { get; set; } = string.Empty;
    }

    public sealed class ConfirmUniversityVerificationRequest
    {
        public string VerificationCode { get; set; } = string.Empty;
    }

    public sealed class UniversityVerificationChallengeResponse
    {
        public string Status { get; set; } = string.Empty;
        public string MaskedUniversityEmail { get; set; } = string.Empty;
        public DateTimeOffset ExpiresAt { get; set; }
        // Returned only in Development environment to ease local testing without SMTP
        public string? DevVerificationCode { get; set; }
    }

    public sealed class AccountDto
    {
        public Guid AccountId { get; set; }
        public Guid PlayerId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public AccountRole Role { get; set; }
        public AccountStatus Status { get; set; }
        public bool UniversityVerified { get; set; }
        public string? UniversityEmail { get; set; }
        public string? StudentIdNumber { get; set; }
        public CampusAffiliation CampusAffiliation { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset? LastLoginAt { get; set; }
    }

    public sealed class AuthResponse
    {
        public string AccessToken { get; set; } = string.Empty;
        public string RefreshToken { get; set; } = string.Empty;
        public DateTimeOffset AccessTokenExpiresAt { get; set; }
        public AccountDto Account { get; set; } = new AccountDto();
    }
}
