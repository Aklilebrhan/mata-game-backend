using Mata.Contracts.Avatars;
using Mata.Contracts.Sessions;
using Mata.Contracts.World;
using Mata.Domain.Entities.Avatars;
using Mata.Domain.Entities.Economy;
using Mata.Domain.Entities.Moderation;
using Mata.Domain.Entities.Sessions;
using Mata.Domain.Entities.World;
using Mata.Shared;
using Microsoft.EntityFrameworkCore;

namespace Mata.Infrastructure.Persistence;

public static class CampusWorldSeeder
{
    public static async Task SeedAsync(MataDbContext db, CancellationToken ct = default)
    {
        if (!await db.WorldZones.AnyAsync(ct))
        {
            var zones = new List<WorldZone>
            {
                new()
                {
                    Id = CampusWorldConstants.Zones.PiazzaLink,
                    Name = "Piazza & Ambassador Connector",
                    DistrictArea = DistrictArea.Surrounding,
                    ZoneType = ZoneType.Commercial,
                    Description = "Southern connector district with boutiques, cinema, cafes, and minibus terminal.",
                    BoundsMinX = -300, BoundsMaxX = 300, BoundsMinZ = -200, BoundsMaxZ = 250,
                    DefaultSpawnX = 0, DefaultSpawnY = 0, DefaultSpawnZ = 50,
                    IsSafeZone = false
                },
                new()
                {
                    Id = CampusWorldConstants.Zones.FourKiloSquare,
                    Name = "4 Kilo Square (Arat Kilo)",
                    DistrictArea = DistrictArea.AratKilo,
                    ZoneType = ZoneType.Transit,
                    Description = "Bustling Arat Kilo monument junction, bookshops, bajaj stands, and street cafes.",
                    BoundsMinX = -350, BoundsMaxX = 350, BoundsMinZ = 250, BoundsMaxZ = 550,
                    DefaultSpawnX = 0, DefaultSpawnY = 0, DefaultSpawnZ = 400,
                    IsSafeZone = false
                },
                new()
                {
                    Id = CampusWorldConstants.Zones.FourKiloCncs,
                    Name = "4 Kilo Campus (CNCS)",
                    DistrictArea = DistrictArea.AratKilo,
                    ZoneType = ZoneType.Campus,
                    Description = "College of Natural & Computational Sciences: lecture halls, labs, and student commons.",
                    BoundsMinX = -300, BoundsMaxX = 300, BoundsMinZ = 550, BoundsMaxZ = 950,
                    DefaultSpawnX = 40, DefaultSpawnY = 0, DefaultSpawnZ = 700,
                    IsSafeZone = true
                },
                new()
                {
                    Id = CampusWorldConstants.Zones.FiveKiloAait,
                    Name = "5 Kilo Campus (AAiT)",
                    DistrictArea = DistrictArea.AmistKilo,
                    ZoneType = ZoneType.Campus,
                    Description = "Addis Ababa Institute of Technology: engineering workshops, innovation hub, and courts.",
                    BoundsMinX = -300, BoundsMaxX = 300, BoundsMinZ = 950, BoundsMaxZ = 1300,
                    DefaultSpawnX = -25, DefaultSpawnY = 0, DefaultSpawnZ = 1150,
                    IsSafeZone = true
                },
                new()
                {
                    Id = CampusWorldConstants.Zones.FiveKiloDormsMarket,
                    Name = "5 Kilo Dorms & Commercial Strip",
                    DistrictArea = DistrictArea.AmistKilo,
                    ZoneType = ZoneType.Dormitory,
                    Description = "Student dormitories, print/copy centers, buna stalls, barbershops, and street clothing.",
                    BoundsMinX = -350, BoundsMaxX = 350, BoundsMinZ = 1300, BoundsMaxZ = 1650,
                    DefaultSpawnX = 30, DefaultSpawnY = 0, DefaultSpawnZ = 1450,
                    IsSafeZone = false
                },
                new()
                {
                    Id = CampusWorldConstants.Zones.SixKiloMain,
                    Name = "6 Kilo Main Campus (Sidist Kilo)",
                    DistrictArea = DistrictArea.SidistKilo,
                    ZoneType = ZoneType.Campus,
                    Description = "Main University Campus: Kennedy Library, Ras Mekonnen Hall, plaza, and cultural lawn.",
                    BoundsMinX = -350, BoundsMaxX = 350, BoundsMinZ = 1650, BoundsMaxZ = 2050,
                    DefaultSpawnX = 0, DefaultSpawnY = 0, DefaultSpawnZ = 1850,
                    IsSafeZone = true
                },
                new()
                {
                    Id = CampusWorldConstants.Zones.SixKiloGateEntoto,
                    Name = "6 Kilo Gate & Entoto Road Edge",
                    DistrictArea = DistrictArea.SidistKilo,
                    ZoneType = ZoneType.Street,
                    Description = "Northern gate, museum promenade, gym, minibuses, and student evening hangouts.",
                    BoundsMinX = -350, BoundsMaxX = 350, BoundsMinZ = 2050, BoundsMaxZ = 2400,
                    DefaultSpawnX = 15, DefaultSpawnY = 0, DefaultSpawnZ = 2200,
                    IsSafeZone = false
                }
            };
            db.WorldZones.AddRange(zones);
            await db.SaveChangesAsync(ct);
        }

        if (!await db.WorldLandmarks.AnyAsync(ct))
        {
            db.WorldLandmarks.AddRange(
                new WorldLandmark { ZoneId = CampusWorldConstants.Zones.FourKiloSquare, Code = "4k-bajaj-hub", Name = "Arat Kilo Bajaj & Minibus Hub", Category = "Transit", PosX = 8, PosY = 0, PosZ = 405, InteractionRadius = 10, AvailableActionsJson = "[\"RideTransit\"]" },
                new WorldLandmark { ZoneId = CampusWorldConstants.Zones.FourKiloCncs, Code = "4k-science-hall", Name = "4 Kilo Science Lecture Hall", Category = "LectureHall", PosX = 45, PosY = 0, PosZ = 710, InteractionRadius = 12, AvailableActionsJson = "[\"StudySession\",\"Talk\"]" },
                new WorldLandmark { ZoneId = CampusWorldConstants.Zones.FiveKiloAait, Code = "5k-aait-hub", Name = "AAiT Tech Innovation Hub", Category = "LectureHall", PosX = -20, PosY = 0, PosZ = 1155, InteractionRadius = 12, AvailableActionsJson = "[\"StudySession\",\"WorkShift\"]" },
                new WorldLandmark { ZoneId = CampusWorldConstants.Zones.FiveKiloDormsMarket, Code = "5k-buna-corner", Name = "Almaz Buna & Shiro Corner", Category = "Cafe", PosX = 35, PosY = 0, PosZ = 1455, InteractionRadius = 8, AvailableActionsJson = "[\"BrowseShop\",\"WorkShift\"]" },
                new WorldLandmark { ZoneId = CampusWorldConstants.Zones.SixKiloMain, Code = "6k-kennedy-lib", Name = "Kennedy Memorial Library", Category = "Library", PosX = 5, PosY = 0, PosZ = 1860, InteractionRadius = 15, AvailableActionsJson = "[\"StudySession\"]" },
                new WorldLandmark { ZoneId = CampusWorldConstants.Zones.PiazzaLink, Code = "pz-style-boutique", Name = "Piazza Campus Threads", Category = "Shop", PosX = 10, PosY = 0, PosZ = 55, InteractionRadius = 8, AvailableActionsJson = "[\"BrowseShop\"]" }
            );
            await db.SaveChangesAsync(ct);
        }

        NpcDefinition? abebeNpc = await db.NpcDefinitions.FirstOrDefaultAsync(n => n.Code == "npc-4k-abebe", ct);
        NpcDefinition? almazNpc = await db.NpcDefinitions.FirstOrDefaultAsync(n => n.Code == "npc-5k-almaz", ct);
        NpcDefinition? profNpc = await db.NpcDefinitions.FirstOrDefaultAsync(n => n.Code == "npc-5k-prof-selamawit", ct);
        NpcDefinition? librarianNpc = await db.NpcDefinitions.FirstOrDefaultAsync(n => n.Code == "npc-6k-dawit", ct);
        NpcDefinition? transitNpc = await db.NpcDefinitions.FirstOrDefaultAsync(n => n.Code == "npc-4k-tigre-bajaj", ct);

        if (abebeNpc is null)
        {
            abebeNpc = new NpcDefinition
            {
                Code = "npc-4k-abebe",
                Name = "Abebe the 4 Kilo Bookseller",
                Role = NpcRole.Vendor,
                ZoneId = CampusWorldConstants.Zones.FourKiloSquare,
                DefaultPosX = 4, DefaultPosY = 0, DefaultPosZ = 402,
                GreetingLine = "Selam! Need textbooks, notebooks, or an express courier gig up to 6 Kilo?",
                WorkShiftWageCredits = 120,
                WorkShiftXp = 60,
                PrefabKey = "npc_vendor_abebe"
            };
            almazNpc = new NpcDefinition
            {
                Code = "npc-5k-almaz",
                Name = "Almaz Buna Stand",
                Role = NpcRole.Barista,
                ZoneId = CampusWorldConstants.Zones.FiveKiloDormsMarket,
                DefaultPosX = 32, DefaultPosY = 0, DefaultPosZ = 1452,
                GreetingLine = "Fresh buna and macchiato! Or help serve the morning student rush for credits.",
                WorkShiftWageCredits = 150,
                WorkShiftXp = 75,
                PrefabKey = "npc_barista_almaz"
            };
            profNpc = new NpcDefinition
            {
                Code = "npc-5k-prof-selamawit",
                Name = "Prof. Selamawit (AAiT)",
                Role = NpcRole.Professor,
                ZoneId = CampusWorldConstants.Zones.FiveKiloAait,
                DefaultPosX = -22, DefaultPosY = 0, DefaultPosZ = 1152,
                GreetingLine = "Welcome to 5 Kilo Engineering. Ready for your lab review or a tutoring shift?",
                WorkShiftWageCredits = 200,
                WorkShiftXp = 110,
                PrefabKey = "npc_prof_selamawit"
            };
            librarianNpc = new NpcDefinition
            {
                Code = "npc-6k-dawit",
                Name = "Ato Dawit (Kennedy Librarian)",
                Role = NpcRole.Librarian,
                ZoneId = CampusWorldConstants.Zones.SixKiloMain,
                DefaultPosX = 2, DefaultPosY = 0, DefaultPosZ = 1855,
                GreetingLine = "Quiet zone! Sign in for a study marathon or help shelving engineering archives.",
                WorkShiftWageCredits = 110,
                WorkShiftXp = 80,
                PrefabKey = "npc_librarian_dawit"
            };
            transitNpc = new NpcDefinition
            {
                Code = "npc-4k-tigre-bajaj",
                Name = "Tigre (4K-5K-6K Bajaj)",
                Role = NpcRole.TransitDriver,
                ZoneId = CampusWorldConstants.Zones.FourKiloSquare,
                DefaultPosX = 8, DefaultPosY = 0, DefaultPosZ = 405,
                GreetingLine = "4 Kilo, 5 Kilo, 6 Kilo, Piazza! Only 15 Credits anywhere on the avenue.",
                WorkShiftWageCredits = 0,
                WorkShiftXp = 0,
                PrefabKey = "npc_driver_tigre"
            };
            var guardNpc = new NpcDefinition
            {
                Code = "npc-6k-gate-guard",
                Name = "Selam (6 Kilo Main Gate)",
                Role = NpcRole.CampusGuard,
                ZoneId = CampusWorldConstants.Zones.SixKiloGateEntoto,
                DefaultPosX = 16, DefaultPosY = 0, DefaultPosZ = 2202,
                GreetingLine = "Have your student ID ready and keep the campus safe!",
                WorkShiftWageCredits = 0,
                WorkShiftXp = 0,
                PrefabKey = "npc_guard_selam"
            };

            db.NpcDefinitions.AddRange(abebeNpc, almazNpc, profNpc, librarianNpc, transitNpc, guardNpc);
            await db.SaveChangesAsync(ct);
        }

        if (!await db.QuestDefinitions.AnyAsync(ct))
        {
            db.QuestDefinitions.AddRange(
                new QuestDefinition
                {
                    Code = "quest-4k-6k-express",
                    Title = "4 Kilo to 6 Kilo Express Textbook Run",
                    Description = "Deliver lab manuals from Abebe's 4 Kilo kiosk to Kennedy Library.",
                    ZoneId = CampusWorldConstants.Zones.FourKiloSquare,
                    GiverNpcId = abebeNpc.Id,
                    TargetCount = 1,
                    RewardCredits = 250,
                    RewardXp = 180,
                    RewardReputation = 15,
                    RequiredLevel = 1,
                    IsRepeatable = true
                },
                new QuestDefinition
                {
                    Code = "quest-5k-aait-prototype",
                    Title = "AAiT Prototype Sprint",
                    Description = "Assist Prof. Selamawit with the 5 Kilo campus robotics demo.",
                    ZoneId = CampusWorldConstants.Zones.FiveKiloAait,
                    GiverNpcId = profNpc!.Id,
                    TargetCount = 1,
                    RewardCredits = 350,
                    RewardXp = 250,
                    RewardReputation = 20,
                    RequiredLevel = 1,
                    IsRepeatable = true
                },
                new QuestDefinition
                {
                    Code = "quest-6k-kennedy-study",
                    Title = "Kennedy Library Study Marathon",
                    Description = "Complete an intensive study block in 6 Kilo Main Campus.",
                    ZoneId = CampusWorldConstants.Zones.SixKiloMain,
                    GiverNpcId = librarianNpc!.Id,
                    TargetCount = 1,
                    RewardCredits = 180,
                    RewardXp = 220,
                    RewardReputation = 18,
                    RequiredLevel = 1,
                    IsRepeatable = true
                }
            );
            await db.SaveChangesAsync(ct);
        }

        if (!await db.ClothingItems.AnyAsync(ct))
        {
            var starterTee = new ClothingItem { Code = "tee-campus-starter", Name = "Campus Classic Tee", Description = "Comfortable cotton tee worn across 4K-6K.", Category = ClothingCategory.Top, Slot = EquipmentSlot.Torso, PrefabAssetKey = "cloth_torso_tee_01", DefaultColorHex = "#2563EB", Rarity = ItemRarity.Common, PriceCredits = 80, IsStarterItem = true };
            var starterJeans = new ClothingItem { Code = "pants-denim-starter", Name = "Everyday Campus Denim", Description = "Durable dark blue jeans.", Category = ClothingCategory.Bottom, Slot = EquipmentSlot.Legs, PrefabAssetKey = "cloth_legs_jeans_01", DefaultColorHex = "#1E3A8A", Rarity = ItemRarity.Common, PriceCredits = 100, IsStarterItem = true };
            var starterSneakers = new ClothingItem { Code = "shoes-sneakers-starter", Name = "Arat Kilo Walkers", Description = "Cushioned sneakers built for walking 4 Kilo to 6 Kilo.", Category = ClothingCategory.Footwear, Slot = EquipmentSlot.Feet, PrefabAssetKey = "cloth_feet_sneakers_01", DefaultColorHex = "#F8FAFC", Rarity = ItemRarity.Common, PriceCredits = 120, IsStarterItem = true };
            var starterPack = new ClothingItem { Code = "bag-student-starter", Name = "Student Daypack", Description = "Holds textbooks, laptop, and buna thermos.", Category = ClothingCategory.Backpack, Slot = EquipmentSlot.Back, PrefabAssetKey = "cloth_back_pack_01", DefaultColorHex = "#334155", Rarity = ItemRarity.Common, PriceCredits = 150, IsStarterItem = true };

            var aaitHoodie = new ClothingItem { Code = "hoodie-5k-aait", Name = "5 Kilo AAiT Engineering Hoodie", Description = "Heavyweight navy hoodie with AAiT emblem.", Category = ClothingCategory.Outerwear, Slot = EquipmentSlot.Jacket, PrefabAssetKey = "cloth_jacket_hoodie_aait", DefaultColorHex = "#0F172A", Rarity = ItemRarity.Rare, PriceCredits = 450, RequiredLevel = 1 };
            var cncsJacket = new ClothingItem { Code = "jacket-4k-cncs", Name = "4 Kilo Science Bomber", Description = "Sleek olive varsity bomber.", Category = ClothingCategory.Outerwear, Slot = EquipmentSlot.Jacket, PrefabAssetKey = "cloth_jacket_bomber_4k", DefaultColorHex = "#14532D", Rarity = ItemRarity.Uncommon, PriceCredits = 380, RequiredLevel = 1 };
            var sixKiloCap = new ClothingItem { Code = "cap-6k-varsity", Name = "6 Kilo Heritage Cap", Description = "Embroidered Sidist Kilo snapback.", Category = ClothingCategory.Headwear, Slot = EquipmentSlot.Head, PrefabAssetKey = "cloth_head_cap_6k", DefaultColorHex = "#991B1B", Rarity = ItemRarity.Uncommon, PriceCredits = 200, RequiredLevel = 1 };
            var shades = new ClothingItem { Code = "eyewear-piazza-shades", Name = "Piazza Sunshades", Description = "Classic street sunglasses.", Category = ClothingCategory.Eyewear, Slot = EquipmentSlot.Eyes, PrefabAssetKey = "cloth_eyes_shades_01", DefaultColorHex = "#111827", Rarity = ItemRarity.Rare, PriceCredits = 300, RequiredLevel = 2 };
            var habeshaScarf = new ClothingItem { Code = "acc-habesha-scarf", Name = "Woven Tibeb Trim Scarf", Description = "Modern campus scarf with traditional tibeb border.", Category = ClothingCategory.Accessory, Slot = EquipmentSlot.Wrist, PrefabAssetKey = "cloth_acc_tibeb_01", DefaultColorHex = "#F59E0B", Rarity = ItemRarity.CampusExclusive, PriceCredits = 550, RequiredLevel = 1 };

            db.ClothingItems.AddRange(starterTee, starterJeans, starterSneakers, starterPack, aaitHoodie, cncsJacket, sixKiloCap, shades, habeshaScarf);
            await db.SaveChangesAsync(ct);

            var macchiato = new WorldItem { Code = "item-macchiato", Name = "Addis Macchiato", Description = "Double-shot buna macchiato from 5 Kilo corner.", Category = "Drink", PriceCredits = 35, IsConsumable = true, EnergyRestore = 35f, HungerRestore = 5f, MoodBoost = 20f };
            var shiroBox = new WorldItem { Code = "item-shiro-box", Name = "Campus Shiro Lunch Box", Description = "Hearty student meal restoring hunger and energy.", Category = "Food", PriceCredits = 95, IsConsumable = true, EnergyRestore = 20f, HungerRestore = 60f, MoodBoost = 15f };
            var energyDrink = new WorldItem { Code = "item-exam-boost", Name = "Finals Night Energy", Description = "High energy boost for late library runs.", Category = "Drink", PriceCredits = 60, IsConsumable = true, EnergyRestore = 55f, HungerRestore = 0f, MoodBoost = 10f };
            var textbook = new WorldItem { Code = "item-algo-book", Name = "Algorithms & Data Structures", Description = "Essential CNCS & AAiT study tome.", Category = "StudyGear", PriceCredits = 220, IsConsumable = false, IsTradable = true };

            db.WorldItems.AddRange(macchiato, shiroBox, energyDrink, textbook);
            await db.SaveChangesAsync(ct);

            db.ShopListings.AddRange(
                new ShopListing { ZoneId = CampusWorldConstants.Zones.FiveKiloDormsMarket, NpcId = almazNpc!.Id, ItemKind = InventoryItemKind.WorldItem, WorldItemId = macchiato.Id, PriceCredits = macchiato.PriceCredits },
                new ShopListing { ZoneId = CampusWorldConstants.Zones.FiveKiloDormsMarket, NpcId = almazNpc.Id, ItemKind = InventoryItemKind.WorldItem, WorldItemId = shiroBox.Id, PriceCredits = shiroBox.PriceCredits },
                new ShopListing { ZoneId = CampusWorldConstants.Zones.FourKiloSquare, NpcId = abebeNpc.Id, ItemKind = InventoryItemKind.WorldItem, WorldItemId = textbook.Id, PriceCredits = textbook.PriceCredits },
                new ShopListing { ZoneId = CampusWorldConstants.Zones.FourKiloSquare, NpcId = abebeNpc.Id, ItemKind = InventoryItemKind.WorldItem, WorldItemId = energyDrink.Id, PriceCredits = energyDrink.PriceCredits },
                new ShopListing { ZoneId = CampusWorldConstants.Zones.PiazzaLink, ItemKind = InventoryItemKind.Clothing, ClothingItemId = aaitHoodie.Id, PriceCredits = aaitHoodie.PriceCredits },
                new ShopListing { ZoneId = CampusWorldConstants.Zones.PiazzaLink, ItemKind = InventoryItemKind.Clothing, ClothingItemId = cncsJacket.Id, PriceCredits = cncsJacket.PriceCredits },
                new ShopListing { ZoneId = CampusWorldConstants.Zones.PiazzaLink, ItemKind = InventoryItemKind.Clothing, ClothingItemId = sixKiloCap.Id, PriceCredits = sixKiloCap.PriceCredits },
                new ShopListing { ZoneId = CampusWorldConstants.Zones.PiazzaLink, ItemKind = InventoryItemKind.Clothing, ClothingItemId = shades.Id, PriceCredits = shades.PriceCredits },
                new ShopListing { ZoneId = CampusWorldConstants.Zones.FiveKiloDormsMarket, ItemKind = InventoryItemKind.Clothing, ClothingItemId = habeshaScarf.Id, PriceCredits = habeshaScarf.PriceCredits }
            );
            await db.SaveChangesAsync(ct);
        }

        if (!await db.BannedTerms.AnyAsync(ct))
        {
            db.BannedTerms.AddRange(
                new BannedTerm { Term = "scam-exploit-link", Severity = "Block", CreatedAt = DateTimeOffset.UtcNow }
            );
            await db.SaveChangesAsync(ct);
        }

        if (!await db.DedicatedServerNodes.AnyAsync(ct))
        {
            var now = DateTimeOffset.UtcNow;
            var defaultNode = new DedicatedServerNode
            {
                ServerKey = "default-local-ngo",
                Region = "addis-local",
                ZoneScope = "FullDistrict",
                PublicHost = "127.0.0.1",
                UdpPort = 7777,
                Status = ServerNodeStatus.Healthy,
                CurrentPlayers = 0,
                MaxPlayers = 128,
                ServerVersion = "1.0.0",
                RegisteredAt = now,
                LastHeartbeatAt = now
            };
            db.DedicatedServerNodes.Add(defaultNode);
            db.MultiplayerSessions.Add(new MultiplayerSession
            {
                SessionCode = "MATA-4K6K-01",
                Name = "4 Kilo - 6 Kilo Main Open World",
                WorldShard = "MainCampusDistrict",
                Mode = SessionMode.OpenWorld,
                Visibility = SessionVisibility.Public,
                Status = SessionStatus.Open,
                ServerNodeId = defaultNode.Id,
                MaxPlayers = 64,
                CurrentPlayerCount = 0,
                CreatedAt = now
            });
            await db.SaveChangesAsync(ct);
        }
    }
}
