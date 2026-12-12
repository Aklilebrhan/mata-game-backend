using System.Security.Claims;
using Mata.Application.Abstractions.Realtime;
using Mata.Application.WorldState;
using Mata.Contracts.Avatars;
using Mata.Contracts.Community;
using Mata.Contracts.Notifications;
using Mata.Contracts.WorldState;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Mata.Api.Realtime;

internal static class HubClaimExtensions
{
    public static Guid GetPlayerId(this HubCallerContext context) =>
        Guid.TryParse(context.User?.FindFirstValue("player_id"), out var id) ? id : Guid.Empty;
}

[Authorize]
public sealed class WorldHub(IPlayerStateService stateService) : Hub
{
    public override async Task OnConnectedAsync()
    {
        var playerId = Context.GetPlayerId();
        if (playerId != Guid.Empty)
            await Groups.AddToGroupAsync(Context.ConnectionId, $"player:{playerId:N}");

        await base.OnConnectedAsync();
    }

    public Task JoinSessionGroup(Guid sessionId) =>
        Groups.AddToGroupAsync(Context.ConnectionId, $"session:{sessionId:N}");

    public Task LeaveSessionGroup(Guid sessionId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, $"session:{sessionId:N}");

    public Task JoinZoneGroup(string zoneId) =>
        Groups.AddToGroupAsync(Context.ConnectionId, $"zone:{zoneId}");

    public Task LeaveZoneGroup(string zoneId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, $"zone:{zoneId}");

    public async Task UpdatePlayerState(PlayerRealTimeStateDto state)
    {
        var playerId = Context.GetPlayerId();
        if (playerId == Guid.Empty) return;
        await stateService.UpdateSelfStateAsync(playerId, state, Context.ConnectionAborted);
    }
}

[Authorize]
public sealed class ChatHub : Hub
{
    public override async Task OnConnectedAsync()
    {
        var playerId = Context.GetPlayerId();
        if (playerId != Guid.Empty)
            await Groups.AddToGroupAsync(Context.ConnectionId, $"player:{playerId:N}");

        await base.OnConnectedAsync();
    }

    public Task JoinChannel(Guid channelId) =>
        Groups.AddToGroupAsync(Context.ConnectionId, $"channel:{channelId:N}");

    public Task LeaveChannel(Guid channelId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, $"channel:{channelId:N}");
}

[Authorize]
public sealed class NotificationHub : Hub
{
    public override async Task OnConnectedAsync()
    {
        var playerId = Context.GetPlayerId();
        if (playerId != Guid.Empty)
            await Groups.AddToGroupAsync(Context.ConnectionId, $"player:{playerId:N}");

        await base.OnConnectedAsync();
    }
}

public sealed class SignalRRealtimeNotifier(
    IHubContext<WorldHub> worldHub,
    IHubContext<ChatHub> chatHub,
    IHubContext<NotificationHub> notificationHub) : IRealtimeNotifier
{
    public Task BroadcastPlayerStateAsync(PlayerRealTimeStateDto state, CancellationToken ct = default) =>
        worldHub.Clients.Group($"session:{state.SessionId:N}")
            .SendAsync("PlayerStateUpdated", state, ct);

    public Task BroadcastAvatarUpdatedAsync(Guid sessionId, Guid playerId, PlayerAvatarLoadoutDto loadout, CancellationToken ct = default) =>
        worldHub.Clients.Group($"session:{sessionId:N}")
            .SendAsync("AvatarLoadoutUpdated", new { playerId, loadout }, ct);

    public Task SendChatMessageAsync(Guid channelId, ChatMessageDto message, CancellationToken ct = default) =>
        chatHub.Clients.Group($"channel:{channelId:N}")
            .SendAsync("ChatMessageReceived", message, ct);

    public Task SendDirectChatMessageAsync(Guid recipientPlayerId, ChatMessageDto message, CancellationToken ct = default) =>
        chatHub.Clients.Group($"player:{recipientPlayerId:N}")
            .SendAsync("DirectMessageReceived", message, ct);

    public Task SendNotificationAsync(Guid recipientPlayerId, NotificationDto notification, CancellationToken ct = default) =>
        notificationHub.Clients.Group($"player:{recipientPlayerId:N}")
            .SendAsync("NotificationReceived", notification, ct);

    public Task SendPlayerKickedAsync(Guid playerId, string reason, CancellationToken ct = default) =>
        worldHub.Clients.Group($"player:{playerId:N}")
            .SendAsync("ForceDisconnect", new { reason }, ct);
}
