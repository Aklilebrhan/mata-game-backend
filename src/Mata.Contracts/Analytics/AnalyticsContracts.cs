using System;
using System.Collections.Generic;

namespace Mata.Contracts.Analytics
{
    public sealed class TrackEventRequest
    {
        public string EventName { get; set; } = string.Empty;
        public Guid? PlayerId { get; set; }
        public Guid? SessionId { get; set; }
        public string? ZoneId { get; set; }
        public string? PropertiesJson { get; set; }
        public int? DurationMs { get; set; }
    }

    public sealed class TrackEventBatchRequest
    {
        public string Source { get; set; } = "UnityNetcodeServer";
        public List<TrackEventRequest> Events { get; set; } = new List<TrackEventRequest>();
    }

    public sealed class ZoneHeatmapItemDto
    {
        public string ZoneId { get; set; } = string.Empty;
        public string ZoneName { get; set; } = string.Empty;
        public int LivePlayerCount { get; set; }
        public long EventsLast24Hours { get; set; }
    }

    public sealed class AnalyticsOverviewDto
    {
        public DateTimeOffset GeneratedAtUtc { get; set; }
        public long TotalAccounts { get; set; }
        public long TotalPlayers { get; set; }
        public int LiveOnlinePlayers { get; set; }
        public int ActiveSessions { get; set; }
        public int HealthyServerNodes { get; set; }
        public long TotalCreditsInCirculation { get; set; }
        public long EventsLast24Hours { get; set; }
        public int OpenModerationReports { get; set; }
        public List<ZoneHeatmapItemDto> ZoneHeatmap { get; set; } = new List<ZoneHeatmapItemDto>();
        public Dictionary<string, long> TopEventsLast24Hours { get; set; } = new Dictionary<string, long>();
    }
}
