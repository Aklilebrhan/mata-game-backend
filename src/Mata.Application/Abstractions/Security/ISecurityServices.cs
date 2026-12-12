using Mata.Contracts.Accounts;

namespace Mata.Application.Abstractions.Security;

public sealed record GeneratedAccessToken(string Token, string Jti, DateTimeOffset ExpiresAt);

public interface ITokenService
{
    GeneratedAccessToken GenerateAccessToken(Guid accountId, Guid playerId, string username, AccountRole role);
    string GenerateRefreshToken();
}

public interface IPasswordHashService
{
    string HashPassword(string plainPassword);
    bool VerifyPassword(string hashedPassword, string providedPassword);
}

public interface ICurrentUserService
{
    bool IsAuthenticated { get; }
    Guid AccountId { get; }
    Guid PlayerId { get; }
    string Username { get; }
    AccountRole Role { get; }
    string? TokenJti { get; }
    string? IpAddress { get; }
    string? UserAgent { get; }
}
