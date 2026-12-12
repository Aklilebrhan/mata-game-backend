using System.Text.Json;
using Mata.Application.Abstractions.Caching;
using Mata.Contracts.WorldState;
using Mata.Shared;
using StackExchange.Redis;

namespace Mata.Infrastructure.Caching;

public sealed class RedisRealTimeStateStore(IConnectionMultiplexer redis) : IRealTimeStateStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IDatabase _db = redis.GetDatabase();

    public async Task SetPlayerStateAsync(PlayerRealTimeStateDto state, TimeSpan? ttl = null, CancellationToken ct = default)
    {
        var expiry = ttl ?? TimeSpan.FromMinutes(3);
        var stateKey = PlayerKey(state.PlayerId);
        var prevJson = await _db.StringGetAsync(stateKey);

        if (prevJson.HasValue)
        {
            var prev = JsonSerializer.Deserialize<PlayerRealTimeStateDto>(prevJson!, JsonOptions);
            if (prev is not null)
            {
                if (prev.ZoneId != state.ZoneId)
                    await _db.SetRemoveAsync(ZoneKey(prev.ZoneId), state.PlayerId.ToString("N"));

                var prevCell = GetCellCoords(prev.X, prev.Z);
                var nextCell = GetCellCoords(state.X, state.Z);
                if (prev.SessionId != state.SessionId || prevCell != nextCell)
                    await _db.SetRemoveAsync(GridKey(prev.SessionId, prevCell.cx, prevCell.cz), state.PlayerId.ToString("N"));
            }
        }

        var json = JsonSerializer.Serialize(state, JsonOptions);
        var idStr = state.PlayerId.ToString("N");
        var cell = GetCellCoords(state.X, state.Z);

        var batch = _db.CreateBatch();
        var tasks = new List<Task>
        {
            batch.StringSetAsync(stateKey, json, expiry),
            batch.SetAddAsync("world:online", idStr),
            batch.SetAddAsync(ZoneKey(state.ZoneId), idStr),
            batch.KeyExpireAsync(ZoneKey(state.ZoneId), TimeSpan.FromMinutes(15)),
            batch.SetAddAsync(GridKey(state.SessionId, cell.cx, cell.cz), idStr),
            batch.KeyExpireAsync(GridKey(state.SessionId, cell.cx, cell.cz), TimeSpan.FromMinutes(10))
        };
        batch.Execute();
        await Task.WhenAll(tasks);
    }

    public async Task<PlayerRealTimeStateDto?> GetPlayerStateAsync(Guid playerId, CancellationToken ct = default)
    {
        var raw = await _db.StringGetAsync(PlayerKey(playerId));
        return raw.HasValue ? JsonSerializer.Deserialize<PlayerRealTimeStateDto>(raw!, JsonOptions) : null;
    }

    public async Task<IReadOnlyDictionary<Guid, PlayerRealTimeStateDto>> GetPlayerStatesAsync(
        IEnumerable<Guid> playerIds, CancellationToken ct = default)
    {
        var ids = playerIds.Distinct().ToList();
        if (ids.Count == 0) return new Dictionary<Guid, PlayerRealTimeStateDto>();

        var keys = ids.Select(id => (RedisKey)PlayerKey(id)).ToArray();
        var values = await _db.StringGetAsync(keys);
        var result = new Dictionary<Guid, PlayerRealTimeStateDto>(ids.Count);

        for (var i = 0; i < ids.Count; i++)
        {
            if (values[i].HasValue)
            {
                var dto = JsonSerializer.Deserialize<PlayerRealTimeStateDto>(values[i]!, JsonOptions);
                if (dto is not null)
                    result[ids[i]] = dto;
            }
        }

        return result;
    }

    public async Task RemovePlayerStateAsync(Guid playerId, Guid? sessionId = null, string? zoneId = null, CancellationToken ct = default)
    {
        var prev = await GetPlayerStateAsync(playerId, ct);
        var idStr = playerId.ToString("N");

        await _db.KeyDeleteAsync(PlayerKey(playerId));
        await _db.SetRemoveAsync("world:online", idStr);

        var z = zoneId ?? prev?.ZoneId;
        if (!string.IsNullOrWhiteSpace(z))
            await _db.SetRemoveAsync(ZoneKey(z), idStr);

        if (prev is not null)
        {
            var cell = GetCellCoords(prev.X, prev.Z);
            await _db.SetRemoveAsync(GridKey(prev.SessionId, cell.cx, cell.cz), idStr);
        }
    }

    public async Task<IReadOnlyList<PlayerRealTimeStateDto>> GetNearbyPlayersAsync(
        Guid sessionId, float x, float z, float radiusMeters, CancellationToken ct = default)
    {
        var cellRadius = (int)Math.Ceiling(radiusMeters / CampusWorldConstants.SpatialGridCellSizeMeters);
        var (cx, cz) = GetCellCoords(x, z);

        var candidateIds = new HashSet<Guid>();
        for (var dx = -cellRadius; dx <= cellRadius; dx++)
        {
            for (var dz = -cellRadius; dz <= cellRadius; dz++)
            {
                var members = await _db.SetMembersAsync(GridKey(sessionId, cx + dx, cz + dz));
                foreach (var m in members)
                {
                    if (Guid.TryParseExact(m.ToString(), "N", out var pid))
                        candidateIds.Add(pid);
                }
            }
        }

        if (candidateIds.Count == 0)
            return [];

        var states = await GetPlayerStatesAsync(candidateIds, ct);
        var rSq = radiusMeters * radiusMeters;

        return states.Values
            .Where(s => s.SessionId == sessionId)
            .Where(s =>
            {
                var ddx = s.X - x;
                var ddz = s.Z - z;
                return (ddx * ddx + ddz * ddz) <= rSq;
            })
            .ToList();
    }

    public async Task<IReadOnlyList<PlayerRealTimeStateDto>> GetZonePlayersAsync(
        string zoneId, Guid? sessionId = null, CancellationToken ct = default)
    {
        var members = await _db.SetMembersAsync(ZoneKey(zoneId));
        var ids = members
            .Select(m => Guid.TryParseExact(m.ToString(), "N", out var g) ? g : Guid.Empty)
            .Where(g => g != Guid.Empty)
            .ToList();

        var states = await GetPlayerStatesAsync(ids, ct);
        return states.Values
            .Where(s => s.ZoneId == zoneId && (!sessionId.HasValue || s.SessionId == sessionId.Value))
            .ToList();
    }

    public async Task<IReadOnlyDictionary<string, int>> GetZonePopulationsAsync(CancellationToken ct = default)
    {
        var result = new Dictionary<string, int>();
        foreach (var zoneId in CampusWorldConstants.Zones.All)
        {
            var players = await GetZonePlayersAsync(zoneId, null, ct);
            result[zoneId] = players.Count;
        }
        return result;
    }

    public async Task<int> GetOnlinePlayerCountAsync(CancellationToken ct = default)
    {
        var members = await _db.SetMembersAsync("world:online");
        var ids = members
            .Select(m => Guid.TryParseExact(m.ToString(), "N", out var g) ? g : Guid.Empty)
            .Where(g => g != Guid.Empty)
            .ToList();
        var active = await GetPlayerStatesAsync(ids, ct);
        return active.Count;
    }

    public async Task StoreJoinTicketAsync(JoinTicketPayload ticket, TimeSpan ttl, CancellationToken ct = default)
    {
        var json = JsonSerializer.Serialize(ticket, JsonOptions);
        await _db.StringSetAsync(TicketKey(ticket.TicketId), json, ttl);
    }

    public async Task<JoinTicketPayload?> ConsumeJoinTicketAsync(string ticketId, CancellationToken ct = default)
    {
        var val = await _db.StringGetDeleteAsync(TicketKey(ticketId));
        return val.HasValue ? JsonSerializer.Deserialize<JoinTicketPayload>(val!, JsonOptions) : null;
    }

    public async Task EnqueueServerKickAsync(string serverKey, Guid playerId, CancellationToken ct = default)
    {
        await _db.ListRightPushAsync(KickKey(serverKey), playerId.ToString("N"));
        await _db.KeyExpireAsync(KickKey(serverKey), TimeSpan.FromMinutes(10));
    }

    public async Task<IReadOnlyList<Guid>> DequeueServerKicksAsync(string serverKey, CancellationToken ct = default)
    {
        var key = KickKey(serverKey);
        var result = new List<Guid>();
        while (true)
        {
            var item = await _db.ListLeftPopAsync(key);
            if (!item.HasValue) break;
            if (Guid.TryParseExact(item.ToString(), "N", out var pid))
                result.Add(pid);
        }
        return result;
    }

    public async Task RevokeTokenJtiAsync(string jti, TimeSpan ttl, CancellationToken ct = default) =>
        await _db.StringSetAsync($"auth:revoked:{jti}", "1", ttl);

    public async Task<bool> IsTokenJtiRevokedAsync(string jti, CancellationToken ct = default) =>
        await _db.KeyExistsAsync($"auth:revoked:{jti}");

    public async Task SetAccountBlockedAsync(Guid accountId, DateTimeOffset? until, CancellationToken ct = default)
    {
        var key = $"auth:blocked:{accountId:N}";
        if (!until.HasValue)
        {
            await _db.KeyDeleteAsync(key);
            return;
        }

        var ttl = until.Value - DateTimeOffset.UtcNow;
        if (ttl > TimeSpan.Zero)
            await _db.StringSetAsync(key, until.Value.ToString("O"), ttl);
    }

    public async Task<bool> IsAccountBlockedAsync(Guid accountId, CancellationToken ct = default) =>
        await _db.KeyExistsAsync($"auth:blocked:{accountId:N}");

    public async Task PublishChannelEventAsync(string channel, string payloadJson, CancellationToken ct = default) =>
        await redis.GetSubscriber().PublishAsync(RedisChannel.Literal(channel), payloadJson);

    public async Task<long> IncrementCounterAsync(string key, long delta = 1, CancellationToken ct = default) =>
        await _db.StringIncrementAsync(key, delta);

    public async Task<long> GetCounterAsync(string key, CancellationToken ct = default)
    {
        var val = await _db.StringGetAsync(key);
        return val.HasValue && long.TryParse(val.ToString(), out var parsed) ? parsed : 0;
    }

    private static string PlayerKey(Guid playerId) => $"player:state:{playerId:N}";
    private static string ZoneKey(string zoneId) => $"world:zone:{zoneId}";
    private static string GridKey(Guid sessionId, int cx, int cz) => $"world:grid:{sessionId:N}:{cx}:{cz}";
    private static string TicketKey(string ticketId) => $"netcode:ticket:{ticketId}";
    private static string KickKey(string serverKey) => $"server:kicks:{serverKey}";

    private static (int cx, int cz) GetCellCoords(float x, float z) => (
        (int)MathF.Floor(x / CampusWorldConstants.SpatialGridCellSizeMeters),
        (int)MathF.Floor(z / CampusWorldConstants.SpatialGridCellSizeMeters));
}
