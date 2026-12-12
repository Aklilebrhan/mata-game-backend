using Mata.Contracts.Moderation;

namespace Mata.Domain.Entities.Moderation;

public sealed class PlayerReport
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ReporterPlayerId { get; set; }
    public Guid TargetPlayerId { get; set; }
    public ReportCategory Category { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? EvidenceJson { get; set; }
    public ReportStatus Status { get; set; } = ReportStatus.Open;
    public Guid? ReviewedByAccountId { get; set; }
    public string? ResolutionNotes { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ResolvedAt { get; set; }
}

public sealed class ModerationAction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TargetAccountId { get; set; }
    public Guid IssuedByAccountId { get; set; }
    public ModerationActionType ActionType { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTimeOffset StartsAt { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset? RevokedAt { get; set; }
}

public sealed class SecurityAuditLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? AccountId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string Severity { get; set; } = "Info";
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public string? DetailsJson { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class BannedTerm
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Term { get; set; } = string.Empty;
    public string Severity { get; set; } = "Block";
    public DateTimeOffset CreatedAt { get; set; }
}
