using Mata.Application.Abstractions.Caching;
using Mata.Application.Abstractions.Persistence;
using Mata.Application.Abstractions.Realtime;
using Mata.Contracts.Analytics;
using Mata.Contracts.Moderation;
using Mata.Contracts.Sessions;
using Mata.Domain.Entities.Analytics;
using Mata.Shared;
using Microsoft.EntityFrameworkCore;

namespace Mata.Application.Analytics;

public interface IAnalyticsService
{
    Task TrackEventAsync(TrackEventRequest request, CancellationToken ct = default);
    Task<int> TrackBatchAsync(TrackEventBatchRequest request, CancellationToken ct = default);
    Task<AnalyticsOverviewDto> GetOverviewAsync(CancellationToken ct = default);
}

public sealed class AnalyticsService(
    IMataDbContext db,
    IRealTimeStateStore stateStore,
    IMataMetrics metrics,
    IClock clock) : IAnalyticsService
{
    public async Task TrackEventAsync(TrackEventRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.EventName))
            return;

        db.AnalyticsEvents.Add(new AnalyticsEvent
        {
            EventName = request.EventName.Trim(),
            PlayerId = request.PlayerId,
            SessionId = request.SessionId,
            ZoneId = request.ZoneId,
            PropertiesJson = request.PropertiesJson,
            DurationMs = request.DurationMs,
            OccurredAt = clock.UtcNow
        });

        await db.SaveChangesAsync(ct);
        await stateStore.IncrementCounterAsync($"metrics:event:{request.EventName.Trim()}", 1, ct);
        metrics.RecordAnalyticsEvent(request.EventName.Trim());
    }

    public async Task<int> TrackBatchAsync(TrackEventBatchRequest request, CancellationToken ct = default)
    {
        var now = clock.UtcNow;
        var validEvents = request.Events
            .Where(e => !string.IsNullOrWhiteSpace(e.EventName))
            .Take(500)
            .ToList();

        foreach (var ev in validEvents)
        {
            var name = ev.EventName.Trim();
            db.AnalyticsEvents.Add(new AnalyticsEvent
            {
                EventName = name,
                PlayerId = ev.PlayerId,
                SessionId = ev.SessionId,
                ZoneId = ev.ZoneId,
                PropertiesJson = ev.PropertiesJson,
                DurationMs = ev.DurationMs,
                OccurredAt = now
            });
            metrics.RecordAnalyticsEvent(name);
        }

        if (validEvents.Count > 0)
            await db.SaveChangesAsync(ct);

        return validEvents.Count;
    }

    public async Task<AnalyticsOverviewDto> GetOverviewAsync(CancellationToken ct = default)
    {
        var now = clock.UtcNow;
        var since24h = now.AddHours(-24);

        var totalAccounts = await db.Accounts.AsNoTracking().LongCountAsync(ct);
        var totalPlayers = await db.PlayerProfiles.AsNoTracking().LongCountAsync(ct);
        var activeSessions = await db.MultiplayerSessions.AsNoTracking()
            .CountAsync(s => s.Status != SessionStatus.Closed, ct);
        var healthyServers = await db.DedicatedServerNodes.AsNoTracking()
            .CountAsync(s => s.Status == ServerNodeStatus.Healthy && s.LastHeartbeatAt >= now.AddSeconds(-45), ct);
        var totalCredits = await db.PlayerWallets.AsNoTracking().SumAsync(w => w.CreditsBalance, ct);
        var openReports = await db.PlayerReports.AsNoTracking()
            .CountAsync(r => r.Status == ReportStatus.Open || r.Status == ReportStatus.UnderReview, ct);

        var eventsLast24h = await db.AnalyticsEvents.AsNoTracking()
            .Where(e => e.OccurredAt >= since24h)
            .LongCountAsync(ct);

        var topEventRows = await db.AnalyticsEvents.AsNoTracking()
            .Where(e => e.OccurredAt >= since24h)
            .GroupBy(e => e.EventName)
            .Select(g => new { EventName = g.Key, Count = g.LongCount() })
            .OrderByDescending(x => x.Count)
            .Take(10)
            .ToListAsync(ct);

        var zoneEvents = await db.AnalyticsEvents.AsNoTracking()
            .Where(e => e.OccurredAt >= since24h && e.ZoneId != null)
            .GroupBy(e => e.ZoneId!)
            .Select(g => new { ZoneId = g.Key, Count = g.LongCount() })
            .ToDictionaryAsync(x => x.ZoneId, x => x.Count, ct);

        var zones = await db.WorldZones.AsNoTracking().ToListAsync(ct);
        var liveZonePops = await stateStore.GetZonePopulationsAsync(ct);
        var liveOnlinePlayers = await stateStore.GetOnlinePlayerCountAsync(ct);

        var heatmap = zones.Select(z => new ZoneHeatmapItemDto
        {
            ZoneId = z.Id,
            ZoneName = z.Name,
            LivePlayerCount = liveZonePops.TryGetValue(z.Id, out var live) ? live : 0,
            EventsLast24Hours = zoneEvents.TryGetValue(z.Id, out var evCount) ? evCount : 0
        }).ToList();

        return new AnalyticsOverviewDto
        {
            GeneratedAtUtc = now,
            TotalAccounts = totalAccounts,
            TotalPlayers = totalPlayers,
            LiveOnlinePlayers = liveOnlinePlayers,
            ActiveSessions = activeSessions,
            HealthyServerNodes = healthyServers,
            TotalCreditsInCirculation = totalCredits,
            EventsLast24Hours = eventsLast24h,
            OpenModerationReports = openReports,
            ZoneHeatmap = heatmap,
            TopEventsLast24Hours = topEventRows.ToDictionary(x => x.EventName, x => x.Count)
        };
    }
}
