using Mata.Api.Common;
using Mata.Api.Security;
using Mata.Application.Analytics;
using Mata.Application.Sessions;
using Mata.Application.WorldState;
using Mata.Contracts.Analytics;
using Mata.Contracts.Sessions;
using Mata.Contracts.WorldState;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Mata.Api.Controllers;

/// <summary>
/// Server-to-backend bridge endpoints invoked by Unity Netcode for GameObjects (NGO) dedicated servers.
/// Authenticated via X-Server-Secret header ("DedicatedServer" scheme).
/// </summary>
[ApiController]
[Route("api/v1/internal/netcode")]
[Authorize(AuthenticationSchemes = DedicatedServerAuthHandler.SchemeName)]
public sealed class NetcodeInternalController(
    ISessionService sessions,
    IPlayerStateService playerStates,
    IAnalyticsService analytics) : ControllerBase
{
    [HttpPost("servers/heartbeat")]
    public async Task<ActionResult<DedicatedServerHeartbeatResponse>> Heartbeat(
        [FromBody] DedicatedServerHeartbeatRequest request,
        CancellationToken ct) =>
        Ok(await sessions.ProcessServerHeartbeatAsync(request, ct));

    [HttpPost("validate-ticket")]
    public async Task<ActionResult<ValidateJoinTicketResponse>> ValidateTicket(
        [FromBody] ValidateJoinTicketRequest request,
        CancellationToken ct) =>
        Ok(await sessions.ValidateJoinTicketAsync(request, ct));

    [HttpPost("sessions/{sessionId:guid}/player-left")]
    public async Task<IActionResult> PlayerLeft(
        Guid sessionId,
        [FromBody] PlayerLeaveSessionRequest request,
        CancellationToken ct) =>
        (await sessions.HandlePlayerLeftAsync(sessionId, request, ct)).ToActionResult(this);

    [HttpPost("state-batch")]
    public async Task<ActionResult<PlayerStateBatchUpdateResponse>> IngestStateBatch(
        [FromBody] PlayerStateBatchUpdateRequest request,
        CancellationToken ct) =>
        Ok(await playerStates.IngestNetcodeBatchAsync(request, ct));

    [HttpPost("analytics-batch")]
    public async Task<ActionResult<object>> IngestAnalytics(
        [FromBody] TrackEventBatchRequest request,
        CancellationToken ct)
    {
        var count = await analytics.TrackBatchAsync(request, ct);
        return Ok(new { accepted = count });
    }
}
