using Mata.Api.Common;
using Mata.Application.Abstractions.Security;
using Mata.Application.WorldState;
using Mata.Contracts.WorldState;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Mata.Api.Controllers;

[ApiController]
[Route("api/v1/world-state")]
[Authorize]
public sealed class WorldStateController(
    IPlayerStateService states,
    ICurrentUserService currentUser) : ControllerBase
{
    [HttpPut("me")]
    public async Task<ActionResult<PlayerRealTimeStateDto>> UpdateMyState(
        [FromBody] PlayerRealTimeStateDto state,
        CancellationToken ct) =>
        (await states.UpdateSelfStateAsync(currentUser.PlayerId, state, ct)).ToActionResult(this);

    [HttpGet("players/{playerId:guid}")]
    public async Task<ActionResult<PlayerRealTimeStateDto>> GetPlayerState(Guid playerId, CancellationToken ct)
    {
        var state = await states.GetPlayerStateAsync(playerId, ct);
        return state is null ? NotFound() : Ok(state);
    }

    [HttpGet("sessions/{sessionId:guid}/nearby")]
    public async Task<ActionResult<NearbyPlayersResponse>> GetNearby(
        Guid sessionId,
        [FromQuery] float x,
        [FromQuery] float z,
        [FromQuery] float radius = 150f,
        CancellationToken ct = default) =>
        Ok(await states.GetNearbyPlayersAsync(sessionId, x, z, radius, ct));

    [HttpGet("zones/{zoneId}/players")]
    public async Task<ActionResult<IReadOnlyList<PlayerRealTimeStateDto>>> GetZonePlayers(
        string zoneId,
        [FromQuery] Guid? sessionId,
        CancellationToken ct) =>
        Ok(await states.GetZonePlayersAsync(zoneId, sessionId, ct));

    [HttpGet("zones/population")]
    public async Task<ActionResult<IReadOnlyList<ZonePopulationDto>>> GetZonePopulations(CancellationToken ct) =>
        Ok(await states.GetZonePopulationsAsync(ct));
}
