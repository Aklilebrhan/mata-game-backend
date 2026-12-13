using Mata.Api.Common;
using Mata.Application.Abstractions.Security;
using Mata.Application.Accounts;
using Mata.Contracts.Accounts;
using Mata.Contracts.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.RateLimiting;

namespace Mata.Api.Controllers;

[ApiController]
[Route("api/v1/accounts")]
public sealed class AccountsController(
    IAccountService accounts,
    ICurrentUserService currentUser,
    IHostEnvironment env) : ControllerBase
{
    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AuthResponse>> Register([FromBody] RegisterAccountRequest request, CancellationToken ct) =>
        (await accounts.RegisterAsync(request, currentUser.IpAddress, currentUser.UserAgent, env.IsDevelopment(), ct))
        .ToActionResult(this);

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest request, CancellationToken ct) =>
        (await accounts.LoginAsync(request, currentUser.IpAddress, currentUser.UserAgent, ct))
        .ToActionResult(this);

    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Refresh([FromBody] RefreshTokenRequest request, CancellationToken ct) =>
        (await accounts.RefreshAsync(request, currentUser.IpAddress, ct))
        .ToActionResult(this);

    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout(
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] LogoutRequest? request,
        CancellationToken ct)
    {
        if (currentUser.AccountId == Guid.Empty)
            return Unauthorized();

        return (await accounts.LogoutAsync(currentUser.AccountId, request?.RefreshToken, currentUser.TokenJti, ct))
            .ToActionResult(this);
    }

    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(AccountDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AccountDto>> GetMe(CancellationToken ct) =>
        currentUser.AccountId == Guid.Empty
            ? Unauthorized()
            : (await accounts.GetMyAccountAsync(currentUser.AccountId, ct)).ToActionResult(this);

    [HttpPost("change-password")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken ct) =>
        currentUser.AccountId == Guid.Empty
            ? Unauthorized()
            : (await accounts.ChangePasswordAsync(currentUser.AccountId, request, ct)).ToActionResult(this);

    [HttpPost("university-verification/request")]
    [Authorize]
    [ProducesResponseType(typeof(UniversityVerificationChallengeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UniversityVerificationChallengeResponse>> RequestUniversityVerification(
        [FromBody] RequestUniversityVerificationRequest request,
        CancellationToken ct) =>
        currentUser.AccountId == Guid.Empty
            ? Unauthorized()
            : (await accounts.RequestUniversityVerificationAsync(currentUser.AccountId, request, env.IsDevelopment(), ct))
                .ToActionResult(this);

    [HttpPost("university-verification/confirm")]
    [Authorize]
    [ProducesResponseType(typeof(AccountDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AccountDto>> ConfirmUniversityVerification(
        [FromBody] ConfirmUniversityVerificationRequest request,
        CancellationToken ct) =>
        currentUser.AccountId == Guid.Empty
            ? Unauthorized()
            : (await accounts.ConfirmUniversityVerificationAsync(currentUser.AccountId, request, ct))
                .ToActionResult(this);

    [HttpDelete("me")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> RequestDeletion(CancellationToken ct) =>
        currentUser.AccountId == Guid.Empty
            ? Unauthorized()
            : (await accounts.RequestAccountDeletionAsync(currentUser.AccountId, ct)).ToActionResult(this);
}
