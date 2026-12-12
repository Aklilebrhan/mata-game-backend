namespace Mata.Domain.Entities.Analytics;

public sealed class AnalyticsEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string EventName { get; set; } = string.Empty;
    public Guid? PlayerId { get; set; }
    public Guid? SessionId { get; set; }
    public string? ZoneId { get; set; }
    public string? PropertiesJson { get; set; }
    public int? DurationMs { get; set; }
    public DateTimeOffset OccurredAt { get; set; }
}
