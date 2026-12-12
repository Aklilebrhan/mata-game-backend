using System;
using System.Collections.Generic;
using Mata.Contracts.Avatars;
using Mata.Contracts.Profiles;

namespace Mata.Contracts.Sessions
{
    public enum SessionMode
    {
        OpenWorld = 0,
        StudySession = 1,
        CampusEvent = 2,
        Roleplay = 3
    }

    public enum SessionVisibility
    {
        Public = 0,
        FriendsOnly = 1,
        Private = 2
    }

    public enum SessionStatus
    {
        Open = 0,
        Full = 1,
        InProgress = 2,
        Closed = 3
    }

    public enum ServerNodeStatus
    {
        Starting = 0,
        Healthy = 1,
        Draining = 2,
        Offline = 3
    }

    public sealed class CreateSessionRequest
    {
        public string Name { get; set; } = string.Empty;
        public string WorldShard { get; set; } = "MainCampusDistrict";
        public SessionMode Mode { get; set; } = SessionMode.OpenWorld;
        public SessionVisibility Visibility { get; set; } = SessionVisibility.Public;
        public int MaxPlayers { get; set; } = 64;
        public string PreferredZoneId { get; set; } = "4kilo-square";
    }

    public sealed class MatchmakeRequest
    {
        public SessionMode Mode { get; set; } = SessionMode.OpenWorld;
        public string PreferredZoneId { get; set; } = "4kilo-square";
        public string? PreferredWorldShard { get; set; }
    }

    public sealed class SessionSummaryDto
    {
        public Guid SessionId { get; set; }
        public string SessionCode { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string WorldShard { get; set; } = string.Empty;
        public SessionMode Mode { get; set; }
        public SessionVisibility Visibility { get; set; }
        public SessionStatus Status { get; set; }
        public int CurrentPlayerCount { get; set; }
        public int MaxPlayers { get; set; }
        public string ServerHost { get; set; } = string.Empty;
        public int UdpPort { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
    }

    public sealed class JoinSessionResponse
    {
        public Guid SessionId { get; set; }
        public string SessionCode { get; set; } = string.Empty;
        public string ServerHost { get; set; } = string.Empty;
        public int UdpPort { get; set; }
        public string JoinTicket { get; set; } = string.Empty;
        public DateTimeOffset TicketExpiresAt { get; set; }
        public string SpawnZoneId { get; set; } = "4kilo-square";
        public float SpawnX { get; set; }
        public float SpawnY { get; set; }
        public float SpawnZ { get; set; }
        public float SpawnRotY { get; set; }
    }

    public sealed class DedicatedServerHeartbeatRequest
    {
        public string ServerKey { get; set; } = string.Empty;
        public string Region { get; set; } = "addis-local";
        public string ZoneScope { get; set; } = "FullDistrict";
        public string PublicHost { get; set; } = "127.0.0.1";
        public int UdpPort { get; set; } = 7777;
        public ServerNodeStatus Status { get; set; } = ServerNodeStatus.Healthy;
        public int CurrentPlayers { get; set; }
        public int MaxPlayers { get; set; } = 128;
        public string ServerVersion { get; set; } = "1.0.0";
        public List<Guid> ActiveSessionIds { get; set; } = new List<Guid>();
    }

    public sealed class DedicatedServerHeartbeatResponse
    {
        public Guid ServerNodeId { get; set; }
        public DateTimeOffset ServerTimeUtc { get; set; }
        public List<Guid> KickPlayerIds { get; set; } = new List<Guid>();
    }

    public sealed class ValidateJoinTicketRequest
    {
        public string JoinTicket { get; set; } = string.Empty;
        public Guid SessionId { get; set; }
        public string ServerKey { get; set; } = string.Empty;
    }

    public sealed class ValidateJoinTicketResponse
    {
        public bool IsValid { get; set; }
        public string? RejectReason { get; set; }
        public NetcodePlayerBootstrapDto? Player { get; set; }
    }

    public sealed class NetcodePlayerBootstrapDto
    {
        public Guid AccountId { get; set; }
        public Guid PlayerId { get; set; }
        public Guid SessionId { get; set; }
        public PlayerProfileDto Profile { get; set; } = new PlayerProfileDto();
        public PlayerAvatarLoadoutDto AvatarLoadout { get; set; } = new PlayerAvatarLoadoutDto();
        public long CreditsBalance { get; set; }
        public long TokensBalance { get; set; }
        public string SpawnZoneId { get; set; } = "4kilo-square";
        public float SpawnX { get; set; }
        public float SpawnY { get; set; }
        public float SpawnZ { get; set; }
        public float SpawnRotY { get; set; }
    }

    public sealed class PlayerLeaveSessionRequest
    {
        public Guid PlayerId { get; set; }
        public string Reason { get; set; } = "Disconnected";
        public string LastZoneId { get; set; } = "4kilo-square";
        public float PosX { get; set; }
        public float PosY { get; set; }
        public float PosZ { get; set; }
        public float RotationY { get; set; }
        public float Health { get; set; } = 100f;
        public float Energy { get; set; } = 100f;
        public float Hunger { get; set; } = 100f;
    }
}
