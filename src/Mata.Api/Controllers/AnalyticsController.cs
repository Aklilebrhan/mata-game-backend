using Mata.Application.Abstractions.Security;
using Mata.Application.Analytics;
using Mata.Contracts.Analytics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Mata.Api.Controllers;

[ApiController]
[Route("api/v1/analytics")]
[Authorize]
public sealed class AnalyticsController(
    IAnalyticsService analytics,
    ICurrentUserService currentUser) : ControllerBase
{
    [HttpPost("events")]
    public async Task<IActionResult> TrackEvent([FromBody] TrackEventRequest request, CancellationToken ct)
    {
        request.PlayerId ??= currentUser.PlayerId;
        await analytics.TrackEventAsync(request, ct);
        return Accepted();
    }

    [HttpPost("events/batch")]
    public async Task<ActionResult<object>> TrackBatch([FromBody] TrackEventBatchRequest request, CancellationToken ct)
    {
        var count = await analytics.TrackBatchAsync(request, ct);
        return Accepted(new { accepted = count });
    }

    [HttpGet("overview")]
    [Authorize(Roles = "Moderator,Admin")]
    public async Task<ActionResult<AnalyticsOverviewDto>> GetOverview(CancellationToken ct) =>
        Ok(await analytics.GetOverviewAsync(ct));
}
