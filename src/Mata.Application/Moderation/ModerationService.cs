using Mata.Application.Abstractions.Caching;
using Mata.Application.Abstractions.Persistence;
using Mata.Application.Abstractions.Realtime;
using Mata.Application.Notifications;
using Mata.Contracts.Accounts;
using Mata.Contracts.Common;
using Mata.Contracts.Moderation;
using Mata.Contracts.Notifications;
using Mata.Domain.Entities.Moderation;
using Mata.Shared;
using Microsoft.EntityFrameworkCore;

namespace Mata.Application.Moderation;

public interface IModerationService
{
    Task<Result<PlayerReportDto>> SubmitReportAsync(Guid reporterPlayerId, CreateReportRequest request, CancellationToken ct = default);
    Task<PagedResult<PlayerReportDto>> GetReportsAsync(ReportStatus? status, int page, int pageSize, CancellationToken ct = default);
    Task<Result<PlayerReportDto>> ResolveReportAsync(Guid moderatorAccountId, Guid reportId, ResolveReportRequest request, CancellationToken ct = default);
    Task<Result<ModerationActionDto>> IssueActionAsync(Guid moderatorAccountId, IssueModerationActionRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<SecurityAuditLogDto>> GetAuditLogsAsync(int limit, string? eventType, CancellationToken ct = default);
    Task<IReadOnlyList<string>> GetBannedTermsAsync(CancellationToken ct = default);
    Task<Result> AddBannedTermAsync(string term, CancellationToken ct = default);
}

public sealed class ModerationService(
    IMataDbContext db,
    IRealTimeStateStore stateStore,
    IRealtimeNotifier realtime,
    INotificationService notifications,
    IMataMetrics metrics,
    IClock clock) : IModerationService
{
    public async Task<Result<PlayerReportDto>> SubmitReportAsync(
        Guid reporterPlayerId,
        CreateReportRequest request,
        CancellationToken ct = default)
    {
        if (reporterPlayerId == request.TargetPlayerId)
            return AppError.Validation("moderation.self_report", "You cannot report yourself.");

        if (string.IsNullOrWhiteSpace(request.Description))
            return AppError.Validation("moderation.description_required", "Report description is required.");

        var targetExists = await db.PlayerProfiles.AsNoTracking().AnyAsync(p => p.Id == request.TargetPlayerId, ct);
        if (!targetExists)
            return AppError.NotFound("moderation.target_not_found", "Target player not found.");

        var report = new PlayerReport
        {
            ReporterPlayerId = reporterPlayerId,
            TargetPlayerId = request.TargetPlayerId,
            Category = request.Category,
            Description = request.Description.Trim(),
            EvidenceJson = request.EvidenceJson,
            Status = ReportStatus.Open,
            CreatedAt = clock.UtcNow
        };

        db.PlayerReports.Add(report);
        await db.SaveChangesAsync(ct);

        return ToReportDto(report);
    }

    public async Task<PagedResult<PlayerReportDto>> GetReportsAsync(
        ReportStatus? status,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.PlayerReports.AsNoTracking().AsQueryable();
        if (status.HasValue)
            query = query.Where(r => r.Status == status.Value);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => ToReportDto(r))
            .ToListAsync(ct);

        return new PagedResult<PlayerReportDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }

    public async Task<Result<PlayerReportDto>> ResolveReportAsync(
        Guid moderatorAccountId,
        Guid reportId,
        ResolveReportRequest request,
        CancellationToken ct = default)
    {
        var report = await db.PlayerReports.FirstOrDefaultAsync(r => r.Id == reportId, ct);
        if (report is null)
            return AppError.NotFound("moderation.report_not_found", "Report not found.");

        report.Status = request.Status;
        report.ReviewedByAccountId = moderatorAccountId;
        report.ResolutionNotes = request.ResolutionNotes.Trim();
        report.ResolvedAt = clock.UtcNow;

        await db.SaveChangesAsync(ct);
        return ToReportDto(report);
    }

    public async Task<Result<ModerationActionDto>> IssueActionAsync(
        Guid moderatorAccountId,
        IssueModerationActionRequest request,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Reason))
            return AppError.Validation("moderation.reason_required", "A reason is required for moderation actions.");

        var targetAccount = await db.Accounts
            .Include(a => a.Profile)
            .FirstOrDefaultAsync(a => a.Id == request.TargetAccountId, ct);

        if (targetAccount is null)
            return AppError.NotFound("moderation.account_not_found", "Target account not found.");

        var now = clock.UtcNow;
        DateTimeOffset? expiresAt = request.DurationMinutes.HasValue && request.DurationMinutes.Value > 0
            ? now.AddMinutes(request.DurationMinutes.Value)
            : null;

        var action = new ModerationAction
        {
            TargetAccountId = request.TargetAccountId,
            IssuedByAccountId = moderatorAccountId,
            ActionType = request.ActionType,
            Reason = request.Reason.Trim(),
            StartsAt = now,
            ExpiresAt = expiresAt,
            IsActive = true
        };
        db.ModerationActions.Add(action);

        switch (request.ActionType)
        {
            case ModerationActionType.Warning:
                if (targetAccount.Profile is not null)
                {
                    await notifications.DispatchAsync(
                        targetAccount.Profile.Id,
                        NotificationType.ModerationWarning,
                        "Campus Conduct Warning",
                        request.Reason.Trim(),
                        ct: ct);
                }
                break;

            case ModerationActionType.ChatMute:
                targetAccount.MutedUntil = expiresAt ?? now.AddHours(24);
                break;

            case ModerationActionType.TempSuspend:
                targetAccount.Status = AccountStatus.Suspended;
                targetAccount.SuspendedUntil = expiresAt ?? now.AddDays(3);
                await RevokeTokensAndKickAsync(targetAccount.Id, targetAccount.Profile?.Id, targetAccount.SuspendedUntil, request.Reason.Trim(), now, ct);
                break;

            case ModerationActionType.PermanentBan:
                targetAccount.Status = AccountStatus.Banned;
                targetAccount.SuspendedUntil = null;
                await RevokeTokensAndKickAsync(targetAccount.Id, targetAccount.Profile?.Id, now.AddYears(100), request.Reason.Trim(), now, ct);
                break;
        }

        if (request.RelatedReportId.HasValue)
        {
            var report = await db.PlayerReports.FirstOrDefaultAsync(r => r.Id == request.RelatedReportId.Value, ct);
            if (report is not null)
            {
                report.Status = ReportStatus.Resolved;
                report.ReviewedByAccountId = moderatorAccountId;
                report.ResolutionNotes = $"Action issued: {request.ActionType} - {request.Reason}";
                report.ResolvedAt = now;
            }
        }

        db.SecurityAuditLogs.Add(new SecurityAuditLog
        {
            AccountId = targetAccount.Id,
            EventType = $"ModerationAction:{request.ActionType}",
            Severity = request.ActionType == ModerationActionType.PermanentBan ? "Critical" : "Warning",
            DetailsJson = $"{{\"issuedBy\":\"{moderatorAccountId}\",\"reason\":\"{request.Reason.Replace("\"", "")}\"}}",
            CreatedAt = now
        });

        await db.SaveChangesAsync(ct);
        metrics.RecordModerationAction(request.ActionType.ToString());

        return new ModerationActionDto
        {
            Id = action.Id,
            TargetAccountId = action.TargetAccountId,
            IssuedByAccountId = action.IssuedByAccountId,
            ActionType = action.ActionType,
            Reason = action.Reason,
            StartsAt = action.StartsAt,
            ExpiresAt = action.ExpiresAt,
            IsActive = action.IsActive
        };
    }

    public async Task<IReadOnlyList<SecurityAuditLogDto>> GetAuditLogsAsync(int limit, string? eventType, CancellationToken ct = default)
    {
        limit = Math.Clamp(limit, 1, 200);
        var query = db.SecurityAuditLogs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(eventType))
            query = query.Where(l => l.EventType.Contains(eventType));

        return await query
            .OrderByDescending(l => l.CreatedAt)
            .Take(limit)
            .Select(l => new SecurityAuditLogDto
            {
                Id = l.Id,
                AccountId = l.AccountId,
                EventType = l.EventType,
                Severity = l.Severity,
                IpAddress = l.IpAddress,
                DetailsJson = l.DetailsJson,
                CreatedAt = l.CreatedAt
            })
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<string>> GetBannedTermsAsync(CancellationToken ct = default) =>
        await db.BannedTerms.AsNoTracking().OrderBy(t => t.Term).Select(t => t.Term).ToListAsync(ct);

    public async Task<Result> AddBannedTermAsync(string term, CancellationToken ct = default)
    {
        var normalized = term.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(normalized))
            return Result.Failure(AppError.Validation("moderation.empty_term", "Banned term cannot be empty."));

        if (!await db.BannedTerms.AnyAsync(t => t.Term == normalized, ct))
        {
            db.BannedTerms.Add(new BannedTerm
            {
                Term = normalized,
                CreatedAt = clock.UtcNow
            });
            await db.SaveChangesAsync(ct);
        }

        return Result.Success();
    }

    private async Task RevokeTokensAndKickAsync(
        Guid accountId,
        Guid? playerId,
        DateTimeOffset? blockedUntil,
        string reason,
        DateTimeOffset now,
        CancellationToken ct)
    {
        var tokens = await db.RefreshTokens.Where(t => t.AccountId == accountId && t.RevokedAt == null).ToListAsync(ct);
        foreach (var t in tokens)
            t.RevokedAt = now;

        await stateStore.SetAccountBlockedAsync(accountId, blockedUntil, ct);

        if (playerId.HasValue)
        {
            var state = await stateStore.GetPlayerStateAsync(playerId.Value, ct);
            if (state is not null)
            {
                var session = await db.MultiplayerSessions.AsNoTracking()
                    .Include(s => s.ServerNode)
                    .FirstOrDefaultAsync(s => s.Id == state.SessionId, ct);

                if (session?.ServerNode is not null)
                    await stateStore.EnqueueServerKickAsync(session.ServerNode.ServerKey, playerId.Value, ct);

                await realtime.SendPlayerKickedAsync(playerId.Value, reason, ct);
            }
        }
    }

    private static PlayerReportDto ToReportDto(PlayerReport r) => new()
    {
        Id = r.Id,
        ReporterPlayerId = r.ReporterPlayerId,
        TargetPlayerId = r.TargetPlayerId,
        Category = r.Category,
        Description = r.Description,
        Status = r.Status,
        ResolutionNotes = r.ResolutionNotes,
        CreatedAt = r.CreatedAt,
        ResolvedAt = r.ResolvedAt
    };
}
