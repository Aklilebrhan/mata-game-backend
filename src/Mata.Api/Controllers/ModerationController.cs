using Mata.Api.Common;
using Mata.Application.Abstractions.Security;
using Mata.Application.Moderation;
using Mata.Contracts.Common;
using Mata.Contracts.Moderation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Mata.Api.Controllers;

[ApiController]
[Route("api/v1/moderation")]
[Authorize]
public sealed class ModerationController(
    IModerationService moderation,
    ICurrentUserService currentUser) : ControllerBase
{
    [HttpPost("reports")]
    public async Task<ActionResult<PlayerReportDto>> SubmitReport(
        [FromBody] CreateReportRequest request,
        CancellationToken ct) =>
        (await moderation.SubmitReportAsync(currentUser.PlayerId, request, ct)).ToActionResult(this);

    [HttpGet("reports")]
    [Authorize(Roles = "Moderator,Admin")]
    public async Task<ActionResult<PagedResult<PlayerReportDto>>> GetReports(
        [FromQuery] ReportStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken ct = default) =>
        Ok(await moderation.GetReportsAsync(status, page, pageSize, ct));

    [HttpPost("reports/{reportId:guid}/resolve")]
    [Authorize(Roles = "Moderator,Admin")]
    public async Task<ActionResult<PlayerReportDto>> ResolveReport(
        Guid reportId,
        [FromBody] ResolveReportRequest request,
        CancellationToken ct) =>
        (await moderation.ResolveReportAsync(currentUser.AccountId, reportId, request, ct)).ToActionResult(this);

    [HttpPost("actions")]
    [Authorize(Roles = "Moderator,Admin")]
    public async Task<ActionResult<ModerationActionDto>> IssueAction(
        [FromBody] IssueModerationActionRequest request,
        CancellationToken ct) =>
        (await moderation.IssueActionAsync(currentUser.AccountId, request, ct)).ToActionResult(this);

    [HttpGet("audit-logs")]
    [Authorize(Roles = "Moderator,Admin")]
    public async Task<ActionResult<IReadOnlyList<SecurityAuditLogDto>>> GetAuditLogs(
        [FromQuery] int limit = 50,
        [FromQuery] string? eventType = null,
        CancellationToken ct = default) =>
        Ok(await moderation.GetAuditLogsAsync(limit, eventType, ct));

    [HttpGet("banned-terms")]
    [Authorize(Roles = "Moderator,Admin")]
    public async Task<ActionResult<IReadOnlyList<string>>> GetBannedTerms(CancellationToken ct) =>
        Ok(await moderation.GetBannedTermsAsync(ct));

    [HttpPost("banned-terms")]
    [Authorize(Roles = "Moderator,Admin")]
    public async Task<IActionResult> AddBannedTerm([FromBody] BannedTermRequest request, CancellationToken ct) =>
        (await moderation.AddBannedTermAsync(request.Term, ct)).ToActionResult(this);

    public sealed class BannedTermRequest
    {
        public string Term { get; set; } = string.Empty;
    }
}
