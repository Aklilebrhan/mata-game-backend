using System.Collections.Concurrent;
using Mata.Application.Abstractions.Caching;
using Mata.Contracts.WorldState;
using Mata.Shared;

namespace Mata.Infrastructure.Caching;

/// <summary>
/// Thread-safe in-memory real-time store used when Redis is disabled (e.g., automated integration tests).
/// </summary>
public sealed class InMemoryRealTimeStateStore : IRealTimeStateStore
{
    private readonly ConcurrentDictionary<Guid, (PlayerRealTimeStateDto State, DateTimeOffset ExpiresAt)> _states = new();
    private readonly ConcurrentDictionary<string, JoinTicketPayload> _tickets = new();
    private readonly ConcurrentDictionary<string, ConcurrentQueue<Guid>> _kicks = new();
    private readonly ConcurrentDictionary<string, DateTimeOffset> _revokedJtis = new();
    private readonly ConcurrentDictionary<Guid, DateTimeOffset> _blockedAccounts = new();
    private readonly ConcurrentDictionary<string, long> _counters = new();

    public Task SetPlayerStateAsync(PlayerRealTimeStateDto state, TimeSpan? ttl = null, CancellationToken ct = default)
    {
        var exp = DateTimeOffset.UtcNow.Add(ttl ?? TimeSpan.FromMinutes(3));
        _states[state.PlayerId] = (state, exp);
        return Task.CompletedTask;
    }

    public Task<PlayerRealTimeStateDto?> GetPlayerStateAsync(Guid playerId, CancellationToken ct = default)
    {
        if (_states.TryGetValue(playerId, out var entry) && entry.ExpiresAt > DateTimeOffset.UtcNow)
            return Task.FromResult<PlayerRealTimeStateDto?>(entry.State);

        _states.TryRemove(playerId, out _);
        return Task.FromResult<PlayerRealTimeStateDto?>(null);
    }

    public async Task<IReadOnlyDictionary<Guid, PlayerRealTimeStateDto>> GetPlayerStatesAsync(
        IEnumerable<Guid> playerIds, CancellationToken ct = default)
    {
        var dict = new Dictionary<Guid, PlayerRealTimeStateDto>();
        foreach (var id in playerIds.Distinct())
        {
            var s = await GetPlayerStateAsync(id, ct);
            if (s is not null) dict[id] = s;
        }
        return dict;
    }

    public Task RemovePlayerStateAsync(Guid playerId, Guid? sessionId = null, string? zoneId = null, CancellationToken ct = default)
    {
        _states.TryRemove(playerId, out _);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<PlayerRealTimeStateDto>> GetNearbyPlayersAsync(
        Guid sessionId, float x, float z, float radiusMeters, CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow;
        var rSq = radiusMeters * radiusMeters;
        var list = _states.Values
            .Where(v => v.ExpiresAt > now && v.State.SessionId == sessionId)
            .Where(v =>
            {
                var dx = v.State.X - x;
                var dz = v.State.Z - z;
                return (dx * dx + dz * dz) <= rSq;
            })
            .Select(v => v.State)
            .ToList();

        return Task.FromResult<IReadOnlyList<PlayerRealTimeStateDto>>(list);
    }

    public Task<IReadOnlyList<PlayerRealTimeStateDto>> GetZonePlayersAsync(
        string zoneId, Guid? sessionId = null, CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow;
        var list = _states.Values
            .Where(v => v.ExpiresAt > now && v.State.ZoneId == zoneId && (!sessionId.HasValue || v.State.SessionId == sessionId.Value))
            .Select(v => v.State)
            .ToList();

        return Task.FromResult<IReadOnlyList<PlayerRealTimeStateDto>>(list);
    }

    public Task<IReadOnlyDictionary<string, int>> GetZonePopulationsAsync(CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow;
        var counts = CampusWorldConstants.Zones.All.ToDictionary(z => z, _ => 0);
        foreach (var v in _states.Values.Where(x => x.ExpiresAt > now))
        {
            counts[v.State.ZoneId] = counts.TryGetValue(v.State.ZoneId, out var c) ? c + 1 : 1;
        }
        return Task.FromResult<IReadOnlyDictionary<string, int>>(counts);
    }

    public Task<int> GetOnlinePlayerCountAsync(CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow;
        return Task.FromResult(_states.Values.Count(v => v.ExpiresAt > now));
    }

    public Task StoreJoinTicketAsync(JoinTicketPayload ticket, TimeSpan ttl, CancellationToken ct = default)
    {
        _tickets[ticket.TicketId] = ticket;
        return Task.CompletedTask;
    }

    public Task<JoinTicketPayload?> ConsumeJoinTicketAsync(string ticketId, CancellationToken ct = default)
    {
        if (_tickets.TryRemove(ticketId, out var ticket) && ticket.ExpiresAt > DateTimeOffset.UtcNow)
            return Task.FromResult<JoinTicketPayload?>(ticket);
        return Task.FromResult<JoinTicketPayload?>(null);
    }

    public Task EnqueueServerKickAsync(string serverKey, Guid playerId, CancellationToken ct = default)
    {
        var q = _kicks.GetOrAdd(serverKey, _ => new ConcurrentQueue<Guid>());
        q.Enqueue(playerId);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Guid>> DequeueServerKicksAsync(string serverKey, CancellationToken ct = default)
    {
        var result = new List<Guid>();
        if (_kicks.TryGetValue(serverKey, out var q))
        {
            while (q.TryDequeue(out var pid))
                result.Add(pid);
        }
        return Task.FromResult<IReadOnlyList<Guid>>(result);
    }

    public Task RevokeTokenJtiAsync(string jti, TimeSpan ttl, CancellationToken ct = default)
    {
        _revokedJtis[jti] = DateTimeOffset.UtcNow.Add(ttl);
        return Task.CompletedTask;
    }

    public Task<bool> IsTokenJtiRevokedAsync(string jti, CancellationToken ct = default)
    {
        if (_revokedJtis.TryGetValue(jti, out var exp) && exp > DateTimeOffset.UtcNow)
            return Task.FromResult(true);
        return Task.FromResult(false);
    }

    public Task SetAccountBlockedAsync(Guid accountId, DateTimeOffset? until, CancellationToken ct = default)
    {
        if (!until.HasValue)
            _blockedAccounts.TryRemove(accountId, out _);
        else
            _blockedAccounts[accountId] = until.Value;
        return Task.CompletedTask;
    }

    public Task<bool> IsAccountBlockedAsync(Guid accountId, CancellationToken ct = default)
    {
        if (_blockedAccounts.TryGetValue(accountId, out var exp) && exp > DateTimeOffset.UtcNow)
            return Task.FromResult(true);
        return Task.FromResult(false);
    }

    public Task PublishChannelEventAsync(string channel, string payloadJson, CancellationToken ct = default) => Task.CompletedTask;

    public Task<long> IncrementCounterAsync(string key, long delta = 1, CancellationToken ct = default) =>
        Task.FromResult(_counters.AddOrUpdate(key, delta, (_, cur) => cur + delta));

    public Task<long> GetCounterAsync(string key, CancellationToken ct = default) =>
        Task.FromResult(_counters.TryGetValue(key, out var val) ? val : 0);
}
