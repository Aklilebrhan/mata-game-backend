using System.Collections.Concurrent;
using System.Diagnostics.Metrics;
using Mata.Application.Abstractions.Realtime;

namespace Mata.Infrastructure.Observability;

public sealed class MataMetrics : IMataMetrics, IDisposable
{
    private readonly Meter _meter = new("Mata.GameBackend", "1.0.0");
    private readonly Counter<long> _loginCounter;
    private readonly Counter<long> _ticketsIssued;
    private readonly Counter<long> _ticketsValidated;
    private readonly Counter<long> _statesAccepted;
    private readonly Counter<long> _statesFlagged;
    private readonly Counter<long> _economyVolume;
    private readonly Counter<long> _chatMessages;
    private readonly Counter<long> _npcInteractions;
    private readonly Counter<long> _moderationActions;
    private readonly Counter<long> _analyticsEvents;

    private readonly ConcurrentDictionary<string, long> _snapshot = new();

    public MataMetrics()
    {
        _loginCounter = _meter.CreateCounter<long>("mata_auth_logins_total");
        _ticketsIssued = _meter.CreateCounter<long>("mata_netcode_tickets_issued_total");
        _ticketsValidated = _meter.CreateCounter<long>("mata_netcode_tickets_validated_total");
        _statesAccepted = _meter.CreateCounter<long>("mata_player_states_accepted_total");
        _statesFlagged = _meter.CreateCounter<long>("mata_anticheat_flags_total");
        _economyVolume = _meter.CreateCounter<long>("mata_economy_credits_volume_total");
        _chatMessages = _meter.CreateCounter<long>("mata_chat_messages_total");
        _npcInteractions = _meter.CreateCounter<long>("mata_npc_interactions_total");
        _moderationActions = _meter.CreateCounter<long>("mata_moderation_actions_total");
        _analyticsEvents = _meter.CreateCounter<long>("mata_analytics_events_total");
    }

    public void RecordLogin(bool success)
    {
        _loginCounter.Add(1, new KeyValuePair<string, object?>("success", success));
        Inc(success ? "mata_auth_logins_success_total" : "mata_auth_logins_failed_total");
    }

    public void RecordJoinTicketIssued()
    {
        _ticketsIssued.Add(1);
        Inc("mata_netcode_tickets_issued_total");
    }

    public void RecordJoinTicketValidated(bool valid)
    {
        _ticketsValidated.Add(1, new KeyValuePair<string, object?>("valid", valid));
        Inc(valid ? "mata_netcode_tickets_valid_total" : "mata_netcode_tickets_rejected_total");
    }

    public void RecordStateBatch(int acceptedCount, int flaggedCount)
    {
        if (acceptedCount > 0)
        {
            _statesAccepted.Add(acceptedCount);
            Inc("mata_player_states_accepted_total", acceptedCount);
        }
        if (flaggedCount > 0)
        {
            _statesFlagged.Add(flaggedCount);
            Inc("mata_anticheat_flags_total", flaggedCount);
        }
    }

    public void RecordEconomyVolume(long creditsDelta, string transactionType)
    {
        var abs = Math.Abs(creditsDelta);
        _economyVolume.Add(abs, new KeyValuePair<string, object?>("type", transactionType));
        Inc("mata_economy_credits_volume_total", abs);
    }

    public void RecordChatMessage()
    {
        _chatMessages.Add(1);
        Inc("mata_chat_messages_total");
    }

    public void RecordNpcInteraction(string action)
    {
        _npcInteractions.Add(1, new KeyValuePair<string, object?>("action", action));
        Inc("mata_npc_interactions_total");
    }

    public void RecordModerationAction(string actionType)
    {
        _moderationActions.Add(1, new KeyValuePair<string, object?>("action", actionType));
        Inc("mata_moderation_actions_total");
    }

    public void RecordAnalyticsEvent(string eventName)
    {
        _analyticsEvents.Add(1, new KeyValuePair<string, object?>("event", eventName));
        Inc("mata_analytics_events_total");
    }

    public IReadOnlyDictionary<string, long> GetSnapshotCounters() => _snapshot;

    private void Inc(string key, long delta = 1) =>
        _snapshot.AddOrUpdate(key, delta, (_, current) => current + delta);

    public void Dispose() => _meter.Dispose();
}
