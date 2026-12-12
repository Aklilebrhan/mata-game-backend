namespace Mata.Shared;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}

public static class CampusWorldConstants
{
    // Spatial cell width in meters for Redis spatial grid buckets (4 Kilo <-> 6 Kilo corridor)
    public const float SpatialGridCellSizeMeters = 100f;
    public const float DefaultNearbyRadiusMeters = 150f;
    public const float MaxInteractionDistanceMeters = 15f;

    // Anti-cheat movement sanity bounds (meters per second, with generous network jitter buffer)
    public const float MaxOnFootSpeedMetersPerSecond = 11.5f;
    public const float MaxVehicleSpeedMetersPerSecond = 45.0f;
    public const float TeleportToleranceMeters = 20.0f;

    // Canonical Zone Keys from 4 Kilo (Arat Kilo) to 6 Kilo (Sidist Kilo) & surrounding district
    public static class Zones
    {
        public const string FourKiloSquare = "4kilo-square";
        public const string FourKiloCncs = "4kilo-cncs";
        public const string FiveKiloAait = "5kilo-aait";
        public const string FiveKiloDormsMarket = "5kilo-dorms-market";
        public const string SixKiloMain = "6kilo-main";
        public const string SixKiloGateEntoto = "6kilo-gate-entoto";
        public const string PiazzaLink = "piazza-link";

        public static readonly IReadOnlyList<string> All =
        [
            FourKiloSquare,
            FourKiloCncs,
            FiveKiloAait,
            FiveKiloDormsMarket,
            SixKiloMain,
            SixKiloGateEntoto,
            PiazzaLink
        ];
    }
}
