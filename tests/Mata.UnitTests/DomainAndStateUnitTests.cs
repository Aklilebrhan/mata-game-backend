using Mata.Application.Abstractions.Caching;
using Mata.Application.WorldState;
using Mata.Contracts.Accounts;
using Mata.Contracts.WorldState;
using Mata.Domain.Entities.Profiles;
using Mata.Domain.Entities.Social;
using Mata.Infrastructure.Caching;
using Mata.Infrastructure.Security;
using Mata.Shared;
using Microsoft.Extensions.Options;
using Xunit;

namespace Mata.UnitTests;

public sealed class DomainAndStateUnitTests
{
    [Fact]
    public void PlayerProfile_AddExperience_LevelsUpAndUpdatesStanding()
    {
        var profile = new PlayerProfile { DisplayName = "Abebe", Level = 1, ExperiencePoints = 0 };

        profile.AddExperience(4000); // sqrt(4000/250) = 4 -> Level 5

        Assert.Equal(5, profile.Level);
        Assert.Equal("Sophomore", profile.AcademicStanding);
    }

    [Fact]
    public void Friendship_BuildPairKey_IsOrderIndependent()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();

        Assert.Equal(Friendship.BuildPairKey(a, b), Friendship.BuildPairKey(b, a));
    }

    [Fact]
    public void AntiCheat_DetectsTeleportOnFoot_AllowsDrivingAndTransit()
    {
        var now = DateTimeOffset.UtcNow;
        var prev = new PlayerRealTimeStateDto
        {
            PlayerId = Guid.NewGuid(),
            X = 0, Z = 400,
            MovementState = MovementState.Walking,
            UpdatedAt = now.AddSeconds(-1)
        };

        // Teleport 200m in 1s on foot -> flagged
        var speedHack = new PlayerRealTimeStateDto
        {
            PlayerId = prev.PlayerId,
            X = 200, Z = 400,
            MovementState = MovementState.Running,
            UpdatedAt = now
        };
        Assert.True(PlayerStateService.IsMovementAnomaly(prev, speedHack, now));

        // Normal walking 5m in 1s -> valid
        var normalWalk = new PlayerRealTimeStateDto
        {
            PlayerId = prev.PlayerId,
            X = 5, Z = 400,
            MovementState = MovementState.Walking,
            UpdatedAt = now
        };
        Assert.False(PlayerStateService.IsMovementAnomaly(prev, normalWalk, now));

        // Bajaj / minibus fast travel between 4 Kilo and 6 Kilo -> allowed
        var transit = new PlayerRealTimeStateDto
        {
            PlayerId = prev.PlayerId,
            X = 0, Z = 1850,
            MovementState = MovementState.RidingTransit,
            UpdatedAt = now
        };
        Assert.False(PlayerStateService.IsMovementAnomaly(prev, transit, now));
    }

    [Fact]
    public async Task InMemoryStateStore_JoinTicketsAreSingleUse_AndSpatialQueriesFilterRadius()
    {
        var store = new InMemoryRealTimeStateStore();
        var sessionId = Guid.NewGuid();
        var ticket = new JoinTicketPayload("tk_test_1", Guid.NewGuid(), Guid.NewGuid(), sessionId, "srv1", DateTimeOffset.UtcNow.AddMinutes(1));

        await store.StoreJoinTicketAsync(ticket, TimeSpan.FromMinutes(1));

        var first = await store.ConsumeJoinTicketAsync("tk_test_1");
        var second = await store.ConsumeJoinTicketAsync("tk_test_1");

        Assert.NotNull(first);
        Assert.Null(second);

        var pNear = new PlayerRealTimeStateDto { PlayerId = Guid.NewGuid(), SessionId = sessionId, ZoneId = "4kilo-square", X = 10, Z = 410 };
        var pFar = new PlayerRealTimeStateDto { PlayerId = Guid.NewGuid(), SessionId = sessionId, ZoneId = "6kilo-main", X = 0, Z = 1850 };

        await store.SetPlayerStateAsync(pNear);
        await store.SetPlayerStateAsync(pFar);

        var nearby = await store.GetNearbyPlayersAsync(sessionId, 0, 400, 50f);
        Assert.Single(nearby);
        Assert.Equal(pNear.PlayerId, nearby[0].PlayerId);
    }

    [Fact]
    public void PasswordHasherAndJwtService_RoundTripWorks()
    {
        var hasher = new PasswordHashService();
        var hash = hasher.HashPassword("CampusLife#2026");

        Assert.True(hasher.VerifyPassword(hash, "CampusLife#2026"));
        Assert.False(hasher.VerifyPassword(hash, "WrongPassword"));

        var jwt = new JwtTokenService(Options.Create(new JwtOptions()), new SystemClock());
        var token = jwt.GenerateAccessToken(Guid.NewGuid(), Guid.NewGuid(), "abebe_4k", AccountRole.Player);

        Assert.False(string.IsNullOrWhiteSpace(token.Token));
        Assert.False(string.IsNullOrWhiteSpace(token.Jti));
    }
}
