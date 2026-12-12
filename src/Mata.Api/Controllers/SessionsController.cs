using Mata.Api.Common;
using Mata.Application.Abstractions.Security;
using Mata.Application.Sessions;
using Mata.Contracts.Sessions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Mata.Api.Controllers;

[ApiController]
[Route("api/v1/sessions")]
[Authorize]
public sealed class SessionsController(
    ISessionService sessions,
    ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SessionSummaryDto>>> List(
        [FromQuery] SessionMode? mode,
        [FromQuery] string? worldShard,
        CancellationToken ct) =>
        Ok(await sessions.ListSessionsAsync(mode, worldShard, ct));

    [HttpPost]
    public async Task<ActionResult<SessionSummaryDto>> Create(
        [FromBody] CreateSessionRequest request,
        CancellationToken ct) =>
        (await sessions.CreateSessionAsync(currentUser.PlayerId, request, ct)).ToActionResult(this);

    [HttpPost("matchmake")]
    public async Task<ActionResult<JoinSessionResponse>> Matchmake(
        [FromBody] MatchmakeRequest request,
        CancellationToken ct) =>
        (await sessions.MatchmakeAsync(currentUser.AccountId, currentUser.PlayerId, request, ct)).ToActionResult(this);

    [HttpPost("{sessionId:guid}/join")]
    public async Task<ActionResult<JoinSessionResponse>> Join(
        Guid sessionId,
        [FromQuery] string? preferredZoneId,
        CancellationToken ct) =>
        (await sessions.JoinSessionAsync(currentUser.AccountId, currentUser.PlayerId, sessionId, preferredZoneId, ct))
        .ToActionResult(this);
}
