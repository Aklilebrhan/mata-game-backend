using Mata.Api.Common;
using Mata.Application.Abstractions.Security;
using Mata.Application.World;
using Mata.Contracts.World;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Mata.Api.Controllers;

[ApiController]
[Route("api/v1/world")]
[Authorize]
public sealed class WorldController(
    IWorldNpcService world,
    ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet("zones")]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<WorldZoneDto>>> GetZones(CancellationToken ct) =>
        Ok(await world.GetZonesAsync(ct));

    [HttpGet("landmarks")]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<WorldLandmarkDto>>> GetLandmarks(
        [FromQuery] string? zoneId,
        CancellationToken ct) =>
        Ok(await world.GetLandmarksAsync(zoneId, ct));

    [HttpGet("npcs")]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<NpcDto>>> GetNpcs(
        [FromQuery] string? zoneId,
        CancellationToken ct) =>
        Ok(await world.GetNpcsAsync(zoneId, ct));

    [HttpGet("quests")]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<QuestDto>>> GetQuests(
        [FromQuery] string? zoneId,
        CancellationToken ct) =>
        Ok(await world.GetQuestsAsync(zoneId, ct));

    [HttpGet("quests/mine")]
    public async Task<ActionResult<IReadOnlyList<PlayerQuestDto>>> GetMyQuests(CancellationToken ct) =>
        Ok(await world.GetPlayerQuestsAsync(currentUser.PlayerId, ct));

    [HttpPost("npcs/{npcId:guid}/interact")]
    public async Task<ActionResult<NpcInteractionResponse>> InteractWithNpc(
        Guid npcId,
        [FromBody] NpcInteractionRequest request,
        CancellationToken ct) =>
        (await world.InteractWithNpcAsync(currentUser.PlayerId, npcId, request, ct)).ToActionResult(this);
}
