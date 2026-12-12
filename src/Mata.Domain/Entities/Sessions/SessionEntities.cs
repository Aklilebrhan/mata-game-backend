using Mata.Contracts.Sessions;

namespace Mata.Domain.Entities.Sessions;

public sealed class DedicatedServerNode
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string ServerKey { get; set; } = string.Empty;
    public string Region { get; set; } = "addis-local";
    public string ZoneScope { get; set; } = "FullDistrict";
    public string PublicHost { get; set; } = "127.0.0.1";
    public int UdpPort { get; set; } = 7777;
    public ServerNodeStatus Status { get; set; } = ServerNodeStatus.Healthy;
    public int CurrentPlayers { get; set; }
    public int MaxPlayers { get; set; } = 128;
    public string ServerVersion { get; set; } = "1.0.0";
    public DateTimeOffset RegisteredAt { get; set; }
    public DateTimeOffset LastHeartbeatAt { get; set; }
}

public sealed class MultiplayerSession
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string SessionCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string WorldShard { get; set; } = "MainCampusDistrict";
    public SessionMode Mode { get; set; } = SessionMode.OpenWorld;
    public SessionVisibility Visibility { get; set; } = SessionVisibility.Public;
    public SessionStatus Status { get; set; } = SessionStatus.Open;
    public Guid? ServerNodeId { get; set; }
    public Guid? HostPlayerId { get; set; }
    public int MaxPlayers { get; set; } = 64;
    public int CurrentPlayerCount { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? EndedAt { get; set; }

    public DedicatedServerNode? ServerNode { get; set; }
    public List<SessionParticipant> Participants { get; set; } = [];
}

public sealed class SessionParticipant
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SessionId { get; set; }
    public Guid PlayerId { get; set; }
    public string JoinTicketId { get; set; } = string.Empty;
    public bool IsConnected { get; set; }
    public DateTimeOffset JoinedAt { get; set; }
    public DateTimeOffset? LeftAt { get; set; }
    public string? DisconnectReason { get; set; }

    public MultiplayerSession Session { get; set; } = null!;
}
