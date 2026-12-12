using Mata.Api.Common;
using Mata.Application.Abstractions.Security;
using Mata.Application.Profiles;
using Mata.Contracts.Common;
using Mata.Contracts.Profiles;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Mata.Api.Controllers;

[ApiController]
[Route("api/v1/profiles")]
[Authorize]
public sealed class ProfilesController(
    IProfileService profiles,
    ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet("me")]
    public async Task<ActionResult<PlayerProfileDto>> GetMyProfile(CancellationToken ct) =>
        (await profiles.GetProfileAsync(currentUser.PlayerId, currentUser.PlayerId, ct)).ToActionResult(this);

    [HttpPut("me")]
    public async Task<ActionResult<PlayerProfileDto>> UpdateMyProfile([FromBody] UpdatePlayerProfileRequest request, CancellationToken ct) =>
        (await profiles.UpdateMyProfileAsync(currentUser.PlayerId, request, ct)).ToActionResult(this);

    [HttpGet("{playerId:guid}")]
    public async Task<ActionResult<PlayerProfileDto>> GetPlayerProfile(Guid playerId, CancellationToken ct) =>
        (await profiles.GetProfileAsync(currentUser.PlayerId, playerId, ct)).ToActionResult(this);

    [HttpGet("search")]
    public async Task<ActionResult<PagedResult<PlayerProfileDto>>> Search(
        [FromQuery] string? query,
        [FromQuery] string? zoneId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default) =>
        Ok(await profiles.SearchPlayersAsync(query, zoneId, page, pageSize, ct));

    [HttpGet("leaderboard")]
    public async Task<ActionResult<IReadOnlyList<LeaderboardEntryDto>>> Leaderboard(
        [FromQuery] int top = 25,
        CancellationToken ct = default) =>
        Ok(await profiles.GetLeaderboardAsync(top, ct));
}
