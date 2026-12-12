using System;
using System.Collections.Generic;

namespace Mata.Contracts.WorldState
{
    public enum MovementState
    {
        Idle = 0,
        Walking = 1,
        Running = 2,
        Driving = 3,
        RidingTransit = 4,
        Sitting = 5,
        Studying = 6,
        Working = 7,
        InConversation = 8
    }

    public sealed class PlayerRealTimeStateDto
    {
        public Guid PlayerId { get; set; }
        public Guid SessionId { get; set; }
        public string DisplayName { get; set; } = string.Empty;
        public string ZoneId { get; set; } = "4kilo-square";
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }
        public float RotationY { get; set; }
        public float VelX { get; set; }
        public float VelY { get; set; }
        public float VelZ { get; set; }
        public MovementState MovementState { get; set; } = MovementState.Idle;
        public float Health { get; set; } = 100f;
        public float Energy { get; set; } = 100f;
        public float Hunger { get; set; } = 100f;
        public float Mood { get; set; } = 100f;
        public string? VehicleId { get; set; }
        public string? ActiveActivity { get; set; }
        public long NetworkTick { get; set; }
        public DateTimeOffset UpdatedAt { get; set; }
    }

    public sealed class PlayerStateBatchUpdateRequest
    {
        public Guid SessionId { get; set; }
        public string ServerKey { get; set; } = string.Empty;
        public List<PlayerRealTimeStateDto> States { get; set; } = new List<PlayerRealTimeStateDto>();
    }

    public sealed class PlayerStateBatchUpdateResponse
    {
        public int AcceptedCount { get; set; }
        public int FlaggedCount { get; set; }
        public List<Guid> FlaggedPlayerIds { get; set; } = new List<Guid>();
    }

    public sealed class NearbyPlayersResponse
    {
        public Guid SessionId { get; set; }
        public string CenterZoneId { get; set; } = string.Empty;
        public float RadiusMeters { get; set; }
        public List<PlayerRealTimeStateDto> Players { get; set; } = new List<PlayerRealTimeStateDto>();
    }

    public sealed class ZonePopulationDto
    {
        public string ZoneId { get; set; } = string.Empty;
        public string ZoneName { get; set; } = string.Empty;
        public int ActivePlayers { get; set; }
    }
}
