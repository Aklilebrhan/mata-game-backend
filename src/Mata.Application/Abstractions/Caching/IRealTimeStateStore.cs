using Mata.Contracts.WorldState;

namespace Mata.Application.Abstractions.Caching;

public sealed record JoinTicketPayload(
    string TicketId,
    Guid AccountId,
    Guid PlayerId,
    Guid SessionId,
    string ServerKey,
    DateTimeOffset ExpiresAt,
    string SpawnZoneId = "4kilo-square",
    float SpawnX = 0f,
    float SpawnY = 0f,
    float SpawnZ = 0f,
    float SpawnRotY = 0f);

public interface IRealTimeStateStore
{
    // Real-Time Player State (Redis Hashes + Spatial Grid + Zone Sets)
    Task SetPlayerStateAsync(PlayerRealTimeStateDto state, TimeSpan? ttl = null, CancellationToken ct = default);
    Task<PlayerRealTimeStateDto?> GetPlayerStateAsync(Guid playerId, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, PlayerRealTimeStateDto>> GetPlayerStatesAsync(IEnumerable<Guid> playerIds, CancellationToken ct = default);
    Task RemovePlayerStateAsync(Guid playerId, Guid? sessionId = null, string? zoneId = null, CancellationToken ct = default);
    Task<IReadOnlyList<PlayerRealTimeStateDto>> GetNearbyPlayersAsync(Guid sessionId, float x, float z, float radiusMeters, CancellationToken ct = default);
    Task<IReadOnlyList<PlayerRealTimeStateDto>> GetZonePlayersAsync(string zoneId, Guid? sessionId = null, CancellationToken ct = default);
    Task<IReadOnlyDictionary<string, int>> GetZonePopulationsAsync(CancellationToken ct = default);
    Task<int> GetOnlinePlayerCountAsync(CancellationToken ct = default);

    // Unity Netcode Single-Use Join Tickets
    Task StoreJoinTicketAsync(JoinTicketPayload ticket, TimeSpan ttl, CancellationToken ct = default);
    Task<JoinTicketPayload?> ConsumeJoinTicketAsync(string ticketId, CancellationToken ct = default);

    // Dedicated Server Kick Queue
    Task EnqueueServerKickAsync(string serverKey, Guid playerId, CancellationToken ct = default);
    Task<IReadOnlyList<Guid>> DequeueServerKicksAsync(string serverKey, CancellationToken ct = default);

    // Token Revocation & Ban/Mute Enforcement Cache
    Task RevokeTokenJtiAsync(string jti, TimeSpan ttl, CancellationToken ct = default);
    Task<bool> IsTokenJtiRevokedAsync(string jti, CancellationToken ct = default);
    Task SetAccountBlockedAsync(Guid accountId, DateTimeOffset? until, CancellationToken ct = default);
    Task<bool> IsAccountBlockedAsync(Guid accountId, CancellationToken ct = default);

    // Pub/Sub & Counters
    Task PublishChannelEventAsync(string channel, string payloadJson, CancellationToken ct = default);
    Task<long> IncrementCounterAsync(string key, long delta = 1, CancellationToken ct = default);
    Task<long> GetCounterAsync(string key, CancellationToken ct = default);
}
