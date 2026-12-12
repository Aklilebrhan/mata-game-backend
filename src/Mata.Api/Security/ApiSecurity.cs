using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Mata.Application.Abstractions.Caching;
using Mata.Application.Abstractions.Security;
using Mata.Contracts.Accounts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Mata.Api.Security;

public sealed class CurrentUserService(IHttpContextAccessor accessor) : ICurrentUserService
{
    private ClaimsPrincipal? User => accessor.HttpContext?.User;

    public bool IsAuthenticated => User?.Identity?.IsAuthenticated ?? false;

    public Guid AccountId =>
        Guid.TryParse(User?.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? User?.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : Guid.Empty;

    public Guid PlayerId =>
        Guid.TryParse(User?.FindFirstValue("player_id"), out var id) ? id : Guid.Empty;

    public string Username =>
        User?.FindFirstValue(JwtRegisteredClaimNames.UniqueName) ?? User?.Identity?.Name ?? string.Empty;

    public AccountRole Role =>
        Enum.TryParse<AccountRole>(User?.FindFirstValue(ClaimTypes.Role), out var role) ? role : AccountRole.Player;

    public string? TokenJti => User?.FindFirstValue(JwtRegisteredClaimNames.Jti);
    public string? IpAddress => accessor.HttpContext?.Connection.RemoteIpAddress?.ToString();
    public string? UserAgent => accessor.HttpContext?.Request.Headers.UserAgent.ToString();
}

public sealed class InternalServerOptions
{
    public const string SectionName = "InternalServer";
    public string ApiKey { get; set; } = "MATA_DEV_UNITY_NETCODE_SERVER_SECRET_CHANGE_ME";
}

public sealed class DedicatedServerAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IOptions<InternalServerOptions> serverOptions)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "DedicatedServer";
    public const string HeaderName = "X-Server-Secret";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(HeaderName, out var headerValues))
            return Task.FromResult(AuthenticateResult.NoResult());

        var provided = headerValues.ToString();
        var expected = serverOptions.Value.ApiKey;
        if (string.IsNullOrEmpty(provided) || string.IsNullOrEmpty(expected))
            return Task.FromResult(AuthenticateResult.Fail("Missing dedicated server secret."));

        var providedBytes = Encoding.UTF8.GetBytes(provided);
        var expectedBytes = Encoding.UTF8.GetBytes(expected);

        if (providedBytes.Length != expectedBytes.Length ||
            !CryptographicOperations.FixedTimeEquals(providedBytes, expectedBytes))
        {
            return Task.FromResult(AuthenticateResult.Fail("Invalid dedicated server secret."));
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.Name, "UnityNetcodeServer"),
            new Claim(ClaimTypes.Role, "DedicatedServer")
        };
        var identity = new ClaimsIdentity(claims, SchemeName);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}

public sealed class JwtRevocationMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, IRealTimeStateStore stateStore)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var jti = context.User.FindFirstValue(JwtRegisteredClaimNames.Jti);
            if (!string.IsNullOrEmpty(jti) && await stateStore.IsTokenJtiRevokedAsync(jti, context.RequestAborted))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }

            var sub = context.User.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (Guid.TryParse(sub, out var accountId) && await stateStore.IsAccountBlockedAsync(accountId, context.RequestAborted))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }
        }

        await next(context);
    }
}
