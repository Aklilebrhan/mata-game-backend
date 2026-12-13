using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Mata.Api.Security;
using Mata.Contracts.Accounts;
using Mata.Contracts.Analytics;
using Mata.Contracts.Avatars;
using Mata.Contracts.Common;
using Mata.Contracts.Community;
using Mata.Contracts.Economy;
using Mata.Contracts.Moderation;
using Mata.Contracts.Notifications;
using Mata.Contracts.Profiles;
using Mata.Contracts.Sessions;
using Mata.Contracts.Social;
using Mata.Contracts.World;
using Mata.Contracts.WorldState;
using Mata.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Mata.IntegrationTests;

public sealed class FullEndToEndModulesTests : IClassFixture<MataApiFactory>
{
    private readonly MataApiFactory _factory;

    public FullEndToEndModulesTests(MataApiFactory factory)
    {
        _factory = factory;
    }

    private async Task<(HttpClient Client, AuthResponse Auth)> RegisterPlayerAsync(
        string username, CampusAffiliation affiliation = CampusAffiliation.FourKilo)
    {
        var client = _factory.CreateClient();
        var reg = new RegisterAccountRequest
        {
            Username = username,
            Email = $"{username}@example.com",
            Password = "Password!123",
            DisplayName = $"Student {username}",
            CampusAffiliation = affiliation,
            Department = "Computer Science"
        };

        var res = await client.PostAsJsonAsync("/api/v1/accounts/register", reg);
        res.EnsureSuccessStatusCode();
        var auth = (await res.Content.ReadFromJsonAsync<AuthResponse>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return (client, auth);
    }

    [Fact]
    public async Task AccountsProfilesAndAvatarCustomization_WorkEndToEnd()
    {
        var (client, auth) = await RegisterPlayerAsync($"u_{Guid.NewGuid():N}"[..16]);

        // University verification flow (Module 1)
        var verifChallenge = await client.PostAsJsonAsync("/api/v1/accounts/university-verification/request",
            new RequestUniversityVerificationRequest { UniversityEmail = "student@aau.edu.et", StudentIdNumber = "UGR/1234/15" });
        verifChallenge.EnsureSuccessStatusCode();
        var challenge = (await verifChallenge.Content.ReadFromJsonAsync<UniversityVerificationChallengeResponse>())!;
        Assert.False(string.IsNullOrWhiteSpace(challenge.DevVerificationCode));

        var confirmRes = await client.PostAsJsonAsync("/api/v1/accounts/university-verification/confirm",
            new ConfirmUniversityVerificationRequest { VerificationCode = challenge.DevVerificationCode! });
        confirmRes.EnsureSuccessStatusCode();
        var updatedAccount = (await confirmRes.Content.ReadFromJsonAsync<AccountDto>())!;
        Assert.True(updatedAccount.UniversityVerified);

        // Profile update (Module 2)
        var profileRes = await client.PutAsJsonAsync("/api/v1/profiles/me", new UpdatePlayerProfileRequest
        {
            Bio = "Hanging out between 4 Kilo CNCS and 5 Kilo AAiT",
            AcademicYear = 3,
            HomeZoneId = "5kilo-aait"
        });
        profileRes.EnsureSuccessStatusCode();
        var profile = (await profileRes.Content.ReadFromJsonAsync<PlayerProfileDto>())!;
        Assert.Equal("5kilo-aait", profile.HomeZoneId);
        Assert.True(profile.ExperiencePoints >= 150);

        // Avatar customization & starter inventory/equipped items (Module 3)
        var customRes = await client.PutAsJsonAsync("/api/v1/avatars/me/customization", new UpdateAvatarCustomizationRequest
        {
            BodyType = BodyType.Athletic,
            HeightScale = 1.06f,
            SkinToneHex = "#6F4E37",
            HairStyleId = "hair_afro_fade",
            AnimationStyleId = "walk_confident"
        });
        customRes.EnsureSuccessStatusCode();

        var loadout = (await (await client.GetAsync("/api/v1/avatars/me")).Content.ReadFromJsonAsync<PlayerAvatarLoadoutDto>())!;
        Assert.Equal(BodyType.Athletic, loadout.Customization.BodyType);
        Assert.True(loadout.EquippedItems.Count >= 4); // Starter tee, jeans, sneakers, backpack

        var inventory = (await (await client.GetAsync("/api/v1/avatars/me/inventory")).Content.ReadFromJsonAsync<List<PlayerInventoryItemDto>>())!;
        Assert.Contains(inventory, i => i.IsEquipped && i.Slot == EquipmentSlot.Torso);

        // Swagger / OpenAPI document generation succeeds across all controllers
        var swaggerRes = await client.GetAsync("/swagger/v1/swagger.json");
        swaggerRes.EnsureSuccessStatusCode();

        // Malformed null username returns 400 validation instead of 500 NullReferenceException
        var badRegRes = await client.PostAsync("/api/v1/accounts/register",
            new StringContent("{\"username\":null,\"email\":\"x@y.com\",\"password\":\"Password!123\"}",
                System.Text.Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, badRegRes.StatusCode);

        // Logout succeeds with empty body and revokes JWT immediately
        var logoutRes = await client.PostAsync("/api/v1/accounts/logout", null);
        Assert.Equal(HttpStatusCode.NoContent, logoutRes.StatusCode);

        var afterLogout = await client.GetAsync("/api/v1/accounts/me");
        Assert.Equal(HttpStatusCode.Unauthorized, afterLogout.StatusCode);
    }

    [Fact]
    public async Task UnityNetcodeSessionMatchmakingAndRealTimeStateSync_WorkEndToEnd()
    {
        var (playerClient, auth) = await RegisterPlayerAsync($"ngo_{Guid.NewGuid():N}"[..16]);

        var serverClient = _factory.CreateClient();
        serverClient.DefaultRequestHeaders.Add(DedicatedServerAuthHandler.HeaderName, "TEST_NETCODE_SERVER_SECRET");

        // Dedicated server heartbeat
        var hbRes = await serverClient.PostAsJsonAsync("/api/v1/internal/netcode/servers/heartbeat", new DedicatedServerHeartbeatRequest
        {
            ServerKey = "ngo-addis-node-1",
            PublicHost = "10.0.0.5",
            UdpPort = 7777,
            Status = ServerNodeStatus.Healthy,
            CurrentPlayers = 0,
            MaxPlayers = 100
        });
        hbRes.EnsureSuccessStatusCode();

        // Player matchmakes into Open World
        var matchRes = await playerClient.PostAsJsonAsync("/api/v1/sessions/matchmake", new MatchmakeRequest
        {
            Mode = SessionMode.OpenWorld,
            PreferredZoneId = "4kilo-square"
        });
        matchRes.EnsureSuccessStatusCode();
        var join = (await matchRes.Content.ReadFromJsonAsync<JoinSessionResponse>())!;
        Assert.False(string.IsNullOrWhiteSpace(join.JoinTicket));

        // NGO server validates join ticket (consumes once)
        var valRes = await serverClient.PostAsJsonAsync("/api/v1/internal/netcode/validate-ticket", new ValidateJoinTicketRequest
        {
            JoinTicket = join.JoinTicket,
            SessionId = join.SessionId,
            ServerKey = "ngo-addis-node-1"
        });
        valRes.EnsureSuccessStatusCode();
        var validated = (await valRes.Content.ReadFromJsonAsync<ValidateJoinTicketResponse>())!;
        Assert.True(validated.IsValid);
        Assert.NotNull(validated.Player);
        Assert.Equal(auth.Account.PlayerId, validated.Player!.PlayerId);

        // Ticket cannot be reused
        var reuseRes = await (await serverClient.PostAsJsonAsync("/api/v1/internal/netcode/validate-ticket", new ValidateJoinTicketRequest
        {
            JoinTicket = join.JoinTicket,
            SessionId = join.SessionId,
            ServerKey = "ngo-addis-node-1"
        })).Content.ReadFromJsonAsync<ValidateJoinTicketResponse>();
        Assert.False(reuseRes!.IsValid);

        // NGO server pushes real-time player state batch (1 valid move, 1 speedhack leap)
        var now = DateTimeOffset.UtcNow;
        var batchRes = await serverClient.PostAsJsonAsync("/api/v1/internal/netcode/state-batch", new PlayerStateBatchUpdateRequest
        {
            SessionId = join.SessionId,
            ServerKey = "ngo-addis-node-1",
            States =
            [
                new PlayerRealTimeStateDto
                {
                    PlayerId = auth.Account.PlayerId,
                    DisplayName = auth.Account.Username,
                    ZoneId = "4kilo-square",
                    X = join.SpawnX + 2f,
                    Y = 0f,
                    Z = join.SpawnZ + 2f,
                    MovementState = MovementState.Walking,
                    UpdatedAt = now
                },
                new PlayerRealTimeStateDto
                {
                    PlayerId = auth.Account.PlayerId,
                    DisplayName = auth.Account.Username,
                    ZoneId = "6kilo-main",
                    X = 2000f,
                    Y = 0f,
                    Z = 2000f,
                    MovementState = MovementState.Running,
                    UpdatedAt = now
                }
            ]
        });
        batchRes.EnsureSuccessStatusCode();
        var batchResult = (await batchRes.Content.ReadFromJsonAsync<PlayerStateBatchUpdateResponse>())!;
        Assert.Equal(1, batchResult.AcceptedCount);
        Assert.Equal(1, batchResult.FlaggedCount);

        // Nearby & zone queries
        var nearby = (await (await playerClient.GetAsync($"/api/v1/world-state/sessions/{join.SessionId}/nearby?x={join.SpawnX}&z={join.SpawnZ}&radius=50"))
            .Content.ReadFromJsonAsync<NearbyPlayersResponse>())!;
        Assert.Single(nearby.Players);

        // Disconnect saves checkpoint & removes hot Redis presence
        var leftRes = await serverClient.PostAsJsonAsync($"/api/v1/internal/netcode/sessions/{join.SessionId}/player-left",
            new PlayerLeaveSessionRequest
            {
                PlayerId = auth.Account.PlayerId,
                LastZoneId = "5kilo-aait",
                PosX = -20f,
                PosZ = 1152f
            });
        Assert.Equal(HttpStatusCode.NoContent, leftRes.StatusCode);

        var afterState = await playerClient.GetAsync($"/api/v1/world-state/players/{auth.Account.PlayerId}");
        Assert.Equal(HttpStatusCode.NotFound, afterState.StatusCode);
    }

    [Fact]
    public async Task SocialCommunityMessagingAndNotifications_WorkEndToEnd()
    {
        var (clientA, authA) = await RegisterPlayerAsync($"socA_{Guid.NewGuid():N}"[..16]);
        var (clientB, authB) = await RegisterPlayerAsync($"socB_{Guid.NewGuid():N}"[..16]);

        // A sends friend request to B
        var reqRes = await clientA.PostAsJsonAsync("/api/v1/social/friends/requests", new SendFriendRequestDto
        {
            TargetPlayerId = authB.Account.PlayerId
        });
        reqRes.EnsureSuccessStatusCode();
        var reqDto = (await reqRes.Content.ReadFromJsonAsync<FriendRequestItemDto>())!;

        // B has notification
        var notifs = (await (await clientB.GetAsync("/api/v1/notifications?unreadOnly=true"))
            .Content.ReadFromJsonAsync<PagedResult<NotificationDto>>())!;
        Assert.Contains(notifs.Items, n => n.Type == NotificationType.FriendRequest);

        // B accepts
        var accRes = await clientB.PostAsync($"/api/v1/social/friends/requests/{reqDto.FriendshipId}/accept", null);
        accRes.EnsureSuccessStatusCode();

        var friendsA = (await (await clientA.GetAsync("/api/v1/social/friends")).Content.ReadFromJsonAsync<List<FriendDto>>())!;
        Assert.Contains(friendsA, f => f.PlayerId == authB.Account.PlayerId);

        // Community & Chat
        var commRes = await clientA.PostAsJsonAsync("/api/v1/communities", new CreateCommunityRequest
        {
            Name = $"AAiT Coders {Guid.NewGuid():N}"[..20],
            Description = "5 Kilo dev study group",
            Category = CommunityCategory.StudyGroup,
            HomeZoneId = "5kilo-aait"
        });
        commRes.EnsureSuccessStatusCode();
        var comm = (await commRes.Content.ReadFromJsonAsync<CommunityDto>())!;

        (await clientB.PostAsync($"/api/v1/communities/{comm.Id}/join", null)).EnsureSuccessStatusCode();

        var chatRes = await clientB.PostAsJsonAsync($"/api/v1/messages/channels/{comm.DefaultChannelId}",
            new SendChannelMessageRequest { Content = "Meet at 5 Kilo Innovation Hub at 3 PM!" });
        chatRes.EnsureSuccessStatusCode();

        // Direct message A -> B
        var dmRes = await clientA.PostAsJsonAsync("/api/v1/messages/direct", new SendDirectMessageRequest
        {
            RecipientPlayerId = authB.Account.PlayerId,
            Content = "Grabbing buna at Almaz stand?"
        });
        dmRes.EnsureSuccessStatusCode();

        // B blocks A -> severs friendship & prevents DM
        (await clientB.PostAsJsonAsync("/api/v1/social/blocks", new BlockPlayerRequest
        {
            TargetPlayerId = authA.Account.PlayerId,
            Reason = "Testing block"
        })).EnsureSuccessStatusCode();

        var blockedDm = await clientA.PostAsJsonAsync("/api/v1/messages/direct", new SendDirectMessageRequest
        {
            RecipientPlayerId = authB.Account.PlayerId,
            Content = "Hello?"
        });
        Assert.Equal(HttpStatusCode.Forbidden, blockedDm.StatusCode);
    }

    [Fact]
    public async Task WorldNpcsTransitEconomyAndEquipment_WorkEndToEnd()
    {
        var (clientA, authA) = await RegisterPlayerAsync($"ecoA_{Guid.NewGuid():N}"[..16]);
        var (clientB, authB) = await RegisterPlayerAsync($"ecoB_{Guid.NewGuid():N}"[..16]);

        // List 4 Kilo - 6 Kilo zones & NPCs
        var zones = (await (await clientA.GetAsync("/api/v1/world/zones")).Content.ReadFromJsonAsync<List<WorldZoneDto>>())!;
        Assert.Contains(zones, z => z.Id == "4kilo-square");
        Assert.Contains(zones, z => z.Id == "5kilo-aait");
        Assert.Contains(zones, z => z.Id == "6kilo-main");

        var npcs = (await (await clientA.GetAsync("/api/v1/world/npcs")).Content.ReadFromJsonAsync<List<NpcDto>>())!;
        var almaz = npcs.First(n => n.Code == "npc-5k-almaz");
        var tigre = npcs.First(n => n.Code == "npc-4k-tigre-bajaj");
        var abebe = npcs.First(n => n.Code == "npc-4k-abebe");

        // Work a campus barista shift at 5 Kilo Almaz Buna Stand (+150 Credits)
        var workRes = await clientA.PostAsJsonAsync($"/api/v1/world/npcs/{almaz.Id}/interact", new NpcInteractionRequest
        {
            Action = NpcInteractionAction.WorkShift,
            PlayerPosX = almaz.PosX,
            PlayerPosY = almaz.PosY,
            PlayerPosZ = almaz.PosZ
        });
        workRes.EnsureSuccessStatusCode();
        var workDto = (await workRes.Content.ReadFromJsonAsync<NpcInteractionResponse>())!;
        Assert.Equal(150, workDto.CreditsDelta);

        // Ride Bajaj transit from 4 Kilo Square to 6 Kilo Main Campus (-15 Credits)
        var rideRes = await clientA.PostAsJsonAsync($"/api/v1/world/npcs/{tigre.Id}/interact", new NpcInteractionRequest
        {
            Action = NpcInteractionAction.RideTransit,
            TargetZoneId = "6kilo-main",
            PlayerPosX = tigre.PosX,
            PlayerPosY = tigre.PosY,
            PlayerPosZ = tigre.PosZ
        });
        rideRes.EnsureSuccessStatusCode();
        var rideDto = (await rideRes.Content.ReadFromJsonAsync<NpcInteractionResponse>())!;
        Assert.Equal("6kilo-main", rideDto.TeleportedToZoneId);
        Assert.Equal(-15, rideDto.CreditsDelta);

        // Accept and complete quest from Abebe
        var acceptQuest = await clientA.PostAsJsonAsync($"/api/v1/world/npcs/{abebe.Id}/interact", new NpcInteractionRequest
        {
            Action = NpcInteractionAction.AcceptQuest,
            PlayerPosX = abebe.PosX,
            PlayerPosZ = abebe.PosZ
        });
        acceptQuest.EnsureSuccessStatusCode();

        var completeQuest = await clientA.PostAsJsonAsync($"/api/v1/world/npcs/{abebe.Id}/interact", new NpcInteractionRequest
        {
            Action = NpcInteractionAction.CompleteQuest,
            PlayerPosX = abebe.PosX,
            PlayerPosZ = abebe.PosZ
        });
        completeQuest.EnsureSuccessStatusCode();

        // Buy AAiT Hoodie with idempotency key (replay must not double charge)
        var shops = (await (await clientA.GetAsync("/api/v1/economy/shops")).Content.ReadFromJsonAsync<List<ShopListingDto>>())!;
        var hoodieListing = shops.First(s => s.Code == "hoodie-5k-aait");
        var idemKey = $"buy-{Guid.NewGuid():N}";

        var buy1 = await clientA.PostAsJsonAsync("/api/v1/economy/purchase", new PurchaseItemRequest
        {
            ListingId = hoodieListing.ListingId,
            Quantity = 1,
            IdempotencyKey = idemKey
        });
        buy1.EnsureSuccessStatusCode();
        var walletAfterBuy1 = (await buy1.Content.ReadFromJsonAsync<WalletDto>())!;

        var buy2 = await clientA.PostAsJsonAsync("/api/v1/economy/purchase", new PurchaseItemRequest
        {
            ListingId = hoodieListing.ListingId,
            Quantity = 1,
            IdempotencyKey = idemKey
        });
        buy2.EnsureSuccessStatusCode();
        var walletAfterBuy2 = (await buy2.Content.ReadFromJsonAsync<WalletDto>())!;
        Assert.Equal(walletAfterBuy1.CreditsBalance, walletAfterBuy2.CreditsBalance);

        // Equip newly purchased hoodie
        var inv = (await (await clientA.GetAsync("/api/v1/avatars/me/inventory")).Content.ReadFromJsonAsync<List<PlayerInventoryItemDto>>())!;
        var hoodieInv = inv.First(i => i.Code == "hoodie-5k-aait");
        var equipRes = await clientA.PostAsJsonAsync("/api/v1/avatars/me/equip", new EquipClothingRequest
        {
            PlayerInventoryItemId = hoodieInv.InventoryItemId,
            ColorTintHex = "#1E293B"
        });
        equipRes.EnsureSuccessStatusCode();
        var newLoadout = (await equipRes.Content.ReadFromJsonAsync<PlayerAvatarLoadoutDto>())!;
        Assert.Contains(newLoadout.EquippedItems, e => e.ClothingCode == "hoodie-5k-aait" && e.EquippedColorHex == "#1E293B");

        // P2P Credit Transfer A -> B
        var transferRes = await clientA.PostAsJsonAsync("/api/v1/economy/transfer", new TransferCreditsRequest
        {
            RecipientPlayerId = authB.Account.PlayerId,
            Amount = 100,
            Note = "Lunch split",
            IdempotencyKey = $"tr-{Guid.NewGuid():N}"
        });
        transferRes.EnsureSuccessStatusCode();
        var walletB = (await (await clientB.GetAsync("/api/v1/economy/wallet")).Content.ReadFromJsonAsync<WalletDto>())!;
        Assert.Equal(1100, walletB.CreditsBalance);

        // Buy & consume Addis Macchiato
        var macchiatoListing = shops.First(s => s.Code == "item-macchiato");
        (await clientA.PostAsJsonAsync("/api/v1/economy/purchase", new PurchaseItemRequest
        {
            ListingId = macchiatoListing.ListingId,
            Quantity = 1,
            IdempotencyKey = $"mac-{Guid.NewGuid():N}"
        })).EnsureSuccessStatusCode();

        var invAfterCoffee = (await (await clientA.GetAsync("/api/v1/avatars/me/inventory")).Content.ReadFromJsonAsync<List<PlayerInventoryItemDto>>())!;
        var coffeeInv = invAfterCoffee.First(i => i.Code == "item-macchiato");
        (await clientA.PostAsJsonAsync("/api/v1/economy/items/use", new UseInventoryItemRequest
        {
            PlayerInventoryItemId = coffeeInv.InventoryItemId,
            Quantity = 1
        })).EnsureSuccessStatusCode();

        // P2P Trade: A trades hoodie to B for 50 Credits
        var tradeCreate = await clientA.PostAsJsonAsync("/api/v1/economy/trades", new CreateTradeRequest
        {
            TargetPlayerId = authB.Account.PlayerId,
            OfferedCredits = 0,
            RequestedCredits = 50,
            OfferedItems = [new TradeItemEntry { PlayerInventoryItemId = hoodieInv.InventoryItemId, Quantity = 1 }]
        });
        tradeCreate.EnsureSuccessStatusCode();
        var trade = (await tradeCreate.Content.ReadFromJsonAsync<TradeDto>())!;

        var tradeAccept = await clientB.PostAsync($"/api/v1/economy/trades/{trade.TradeId}/accept", null);
        tradeAccept.EnsureSuccessStatusCode();
        var completedTrade = (await tradeAccept.Content.ReadFromJsonAsync<TradeDto>())!;
        Assert.Equal(TradeStatus.Completed, completedTrade.Status);

        var invB = (await (await clientB.GetAsync("/api/v1/avatars/me/inventory")).Content.ReadFromJsonAsync<List<PlayerInventoryItemDto>>())!;
        Assert.Contains(invB, i => i.Code == "hoodie-5k-aait");
    }

    [Fact]
    public async Task ModerationBanEnforcementAnalyticsAndMonitoring_WorkEndToEnd()
    {
        var (reporterClient, _) = await RegisterPlayerAsync($"rep_{Guid.NewGuid():N}"[..16]);
        var (targetClient, targetAuth) = await RegisterPlayerAsync($"bad_{Guid.NewGuid():N}"[..16]);
        var (modClient, modAuth) = await RegisterPlayerAsync($"mod_{Guid.NewGuid():N}"[..16]);

        // Promote moderator account directly in DB and re-login so JWT carries Moderator role
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MataDbContext>();
            var acc = await db.Accounts.FirstAsync(a => a.Id == modAuth.Account.AccountId);
            acc.Role = AccountRole.Moderator;
            await db.SaveChangesAsync();
        }

        var modLogin = await modClient.PostAsJsonAsync("/api/v1/accounts/login", new LoginRequest
        {
            Identifier = modAuth.Account.Username,
            Password = "Password!123"
        });
        modLogin.EnsureSuccessStatusCode();
        var modToken = (await modLogin.Content.ReadFromJsonAsync<AuthResponse>())!.AccessToken;
        modClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", modToken);

        // Submit report
        var reportRes = await reporterClient.PostAsJsonAsync("/api/v1/moderation/reports", new CreateReportRequest
        {
            TargetPlayerId = targetAuth.Account.PlayerId,
            Category = ReportCategory.Griefing,
            Description = "Blocking 4 Kilo gate entrance"
        });
        reportRes.EnsureSuccessStatusCode();
        var report = (await reportRes.Content.ReadFromJsonAsync<PlayerReportDto>())!;

        // Moderator suspends target
        var modActionRes = await modClient.PostAsJsonAsync("/api/v1/moderation/actions", new IssueModerationActionRequest
        {
            TargetAccountId = targetAuth.Account.AccountId,
            ActionType = ModerationActionType.TempSuspend,
            Reason = "Repeated griefing",
            DurationMinutes = 60,
            RelatedReportId = report.Id
        });
        modActionRes.EnsureSuccessStatusCode();

        // Suspended account is immediately rejected via Redis block middleware (403 Forbidden)
        var targetCheck = await targetClient.GetAsync("/api/v1/profiles/me");
        Assert.Equal(HttpStatusCode.Forbidden, targetCheck.StatusCode);

        // Analytics ingestion + overview + health + metrics
        var trackRes = await modClient.PostAsJsonAsync("/api/v1/analytics/events", new TrackEventRequest
        {
            EventName = "CampusEventJoined",
            ZoneId = "6kilo-main",
            DurationMs = 120
        });
        Assert.Equal(HttpStatusCode.Accepted, trackRes.StatusCode);

        var overview = (await (await modClient.GetAsync("/api/v1/analytics/overview"))
            .Content.ReadFromJsonAsync<AnalyticsOverviewDto>())!;
        Assert.True(overview.TotalAccounts >= 3);
        Assert.Contains(overview.ZoneHeatmap, z => z.ZoneId == "4kilo-square");

        var health = await modClient.GetAsync("/health/live");
        health.EnsureSuccessStatusCode();

        var metricsRes = await modClient.GetAsync("/metrics");
        metricsRes.EnsureSuccessStatusCode();
        var metricsText = await metricsRes.Content.ReadAsStringAsync();
        Assert.Contains("mata_moderation_actions_total", metricsText);
    }
}
