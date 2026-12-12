using Mata.Contracts.Avatars;
using Mata.Contracts.Community;
using Mata.Contracts.Notifications;
using Mata.Contracts.WorldState;

namespace Mata.Application.Abstractions.Realtime;

public interface IRealtimeNotifier
{
    Task BroadcastPlayerStateAsync(PlayerRealTimeStateDto state, CancellationToken ct = default);
    Task BroadcastAvatarUpdatedAsync(Guid sessionId, Guid playerId, PlayerAvatarLoadoutDto loadout, CancellationToken ct = default);
    Task SendChatMessageAsync(Guid channelId, ChatMessageDto message, CancellationToken ct = default);
    Task SendDirectChatMessageAsync(Guid recipientPlayerId, ChatMessageDto message, CancellationToken ct = default);
    Task SendNotificationAsync(Guid recipientPlayerId, NotificationDto notification, CancellationToken ct = default);
    Task SendPlayerKickedAsync(Guid playerId, string reason, CancellationToken ct = default);
}

public interface IMataMetrics
{
    void RecordLogin(bool success);
    void RecordJoinTicketIssued();
    void RecordJoinTicketValidated(bool valid);
    void RecordStateBatch(int acceptedCount, int flaggedCount);
    void RecordEconomyVolume(long creditsDelta, string transactionType);
    void RecordChatMessage();
    void RecordNpcInteraction(string action);
    void RecordModerationAction(string actionType);
    void RecordAnalyticsEvent(string eventName);
    IReadOnlyDictionary<string, long> GetSnapshotCounters();
}
