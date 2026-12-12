using System;

namespace Mata.Contracts.Moderation
{
    public enum ReportCategory
    {
        Harassment = 0,
        CheatingSpeedHack = 1,
        EconomyExploit = 2,
        InappropriateChat = 3,
        Griefing = 4,
        Impersonation = 5
    }

    public enum ReportStatus
    {
        Open = 0,
        UnderReview = 1,
        Resolved = 2,
        Dismissed = 3
    }

    public enum ModerationActionType
    {
        Warning = 0,
        ChatMute = 1,
        TempSuspend = 2,
        PermanentBan = 3
    }

    public sealed class CreateReportRequest
    {
        public Guid TargetPlayerId { get; set; }
        public ReportCategory Category { get; set; }
        public string Description { get; set; } = string.Empty;
        public string? EvidenceJson { get; set; }
    }

    public sealed class PlayerReportDto
    {
        public Guid Id { get; set; }
        public Guid ReporterPlayerId { get; set; }
        public Guid TargetPlayerId { get; set; }
        public ReportCategory Category { get; set; }
        public string Description { get; set; } = string.Empty;
        public ReportStatus Status { get; set; }
        public string? ResolutionNotes { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset? ResolvedAt { get; set; }
    }

    public sealed class IssueModerationActionRequest
    {
        public Guid TargetAccountId { get; set; }
        public ModerationActionType ActionType { get; set; }
        public string Reason { get; set; } = string.Empty;
        public int? DurationMinutes { get; set; }
        public Guid? RelatedReportId { get; set; }
    }

    public sealed class ModerationActionDto
    {
        public Guid Id { get; set; }
        public Guid TargetAccountId { get; set; }
        public Guid IssuedByAccountId { get; set; }
        public ModerationActionType ActionType { get; set; }
        public string Reason { get; set; } = string.Empty;
        public DateTimeOffset StartsAt { get; set; }
        public DateTimeOffset? ExpiresAt { get; set; }
        public bool IsActive { get; set; }
    }

    public sealed class ResolveReportRequest
    {
        public ReportStatus Status { get; set; } = ReportStatus.Resolved;
        public string ResolutionNotes { get; set; } = string.Empty;
    }

    public sealed class SecurityAuditLogDto
    {
        public Guid Id { get; set; }
        public Guid? AccountId { get; set; }
        public string EventType { get; set; } = string.Empty;
        public string Severity { get; set; } = "Info";
        public string? IpAddress { get; set; }
        public string? DetailsJson { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
    }
}
