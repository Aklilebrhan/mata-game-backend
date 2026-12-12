using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Mata.Application.Abstractions.Security;
using Mata.Contracts.Accounts;
using Mata.Shared;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Mata.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    public string Issuer { get; set; } = "MataGameBackend";
    public string Audience { get; set; } = "MataGameClients";
    public string SigningKey { get; set; } = "MATA_DEV_SIGNING_KEY_PLEASE_CHANGE_IN_PROD_MIN_32_CHARS_2026";
    public int AccessTokenMinutes { get; set; } = 60;
}

public sealed class JwtTokenService(IOptions<JwtOptions> options, IClock clock) : ITokenService
{
    private readonly JwtOptions _options = options.Value;

    public GeneratedAccessToken GenerateAccessToken(Guid accountId, Guid playerId, string username, AccountRole role)
    {
        var now = clock.UtcNow;
        var expires = now.AddMinutes(_options.AccessTokenMinutes);
        var jti = Guid.NewGuid().ToString("N");

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, accountId.ToString()),
            new("player_id", playerId.ToString()),
            new(JwtRegisteredClaimNames.UniqueName, username),
            new(ClaimTypes.Name, username),
            new(ClaimTypes.Role, role.ToString()),
            new(JwtRegisteredClaimNames.Jti, jti)
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expires.UtcDateTime,
            signingCredentials: creds);

        return new GeneratedAccessToken(new JwtSecurityTokenHandler().WriteToken(token), jti, expires);
    }

    public string GenerateRefreshToken() => SecurityHelpers.GenerateSecureToken(48);
}

public sealed class PasswordHashService : IPasswordHashService
{
    private readonly PasswordHasher<object> _hasher = new();
    private static readonly object DummyUser = new();

    public string HashPassword(string plainPassword) => _hasher.HashPassword(DummyUser, plainPassword);

    public bool VerifyPassword(string hashedPassword, string providedPassword) =>
        _hasher.VerifyHashedPassword(DummyUser, hashedPassword, providedPassword)
            is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
}
