CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL,
    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
);

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE TABLE accounts (
        "Id" uuid NOT NULL,
        "Username" character varying(32) NOT NULL,
        "NormalizedUsername" character varying(32) NOT NULL,
        "Email" character varying(256) NOT NULL,
        "NormalizedEmail" character varying(256) NOT NULL,
        "PasswordHash" text NOT NULL,
        "Role" integer NOT NULL,
        "Status" integer NOT NULL,
        "UniversityVerified" boolean NOT NULL,
        "UniversityEmail" text,
        "StudentIdNumber" text,
        "CampusAffiliation" integer NOT NULL,
        "MutedUntil" timestamp with time zone,
        "SuspendedUntil" timestamp with time zone,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone NOT NULL,
        "LastLoginAt" timestamp with time zone,
        CONSTRAINT "PK_accounts" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE TABLE analytics_events (
        "Id" uuid NOT NULL,
        "EventName" text NOT NULL,
        "PlayerId" uuid,
        "SessionId" uuid,
        "ZoneId" text,
        "PropertiesJson" text,
        "DurationMs" integer,
        "OccurredAt" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_analytics_events" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE TABLE banned_terms (
        "Id" uuid NOT NULL,
        "Term" text NOT NULL,
        "Severity" text NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_banned_terms" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE TABLE clothing_items (
        "Id" uuid NOT NULL,
        "Code" character varying(64) NOT NULL,
        "Name" text NOT NULL,
        "Description" text NOT NULL,
        "Category" integer NOT NULL,
        "Slot" integer NOT NULL,
        "PrefabAssetKey" text NOT NULL,
        "MaterialVariant" text NOT NULL,
        "DefaultColorHex" text NOT NULL,
        "SupportsColorTint" boolean NOT NULL,
        "Rarity" integer NOT NULL,
        "PriceCredits" bigint NOT NULL,
        "RequiredLevel" integer NOT NULL,
        "IsTradable" boolean NOT NULL,
        "IsStarterItem" boolean NOT NULL,
        "MetadataJson" text NOT NULL,
        CONSTRAINT "PK_clothing_items" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE TABLE communities (
        "Id" uuid NOT NULL,
        "Slug" character varying(80) NOT NULL,
        "Name" text NOT NULL,
        "Description" text NOT NULL,
        "Category" integer NOT NULL,
        "HomeZoneId" text NOT NULL,
        "Visibility" integer NOT NULL,
        "OwnerId" uuid NOT NULL,
        "MemberCount" integer NOT NULL,
        "MaxMembers" integer NOT NULL,
        "BadgeIconKey" text NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_communities" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE TABLE dedicated_server_nodes (
        "Id" uuid NOT NULL,
        "ServerKey" character varying(64) NOT NULL,
        "Region" text NOT NULL,
        "ZoneScope" text NOT NULL,
        "PublicHost" text NOT NULL,
        "UdpPort" integer NOT NULL,
        "Status" integer NOT NULL,
        "CurrentPlayers" integer NOT NULL,
        "MaxPlayers" integer NOT NULL,
        "ServerVersion" text NOT NULL,
        "RegisteredAt" timestamp with time zone NOT NULL,
        "LastHeartbeatAt" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_dedicated_server_nodes" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE TABLE friendships (
        "Id" uuid NOT NULL,
        "RequesterId" uuid NOT NULL,
        "AddresseeId" uuid NOT NULL,
        "NormalizedPairKey" character varying(100) NOT NULL,
        "Status" integer NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "RespondedAt" timestamp with time zone,
        CONSTRAINT "PK_friendships" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE TABLE moderation_actions (
        "Id" uuid NOT NULL,
        "TargetAccountId" uuid NOT NULL,
        "IssuedByAccountId" uuid NOT NULL,
        "ActionType" integer NOT NULL,
        "Reason" text NOT NULL,
        "StartsAt" timestamp with time zone NOT NULL,
        "ExpiresAt" timestamp with time zone,
        "IsActive" boolean NOT NULL,
        "RevokedAt" timestamp with time zone,
        CONSTRAINT "PK_moderation_actions" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE TABLE notification_preferences (
        "Id" uuid NOT NULL,
        "PlayerId" uuid NOT NULL,
        "EnableInGameToasts" boolean NOT NULL,
        "EnableFriendAlerts" boolean NOT NULL,
        "EnableChatAlerts" boolean NOT NULL,
        "EnableEconomyAlerts" boolean NOT NULL,
        "EnableCampusEvents" boolean NOT NULL,
        "MuteAllUntil" timestamp with time zone,
        "UpdatedAt" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_notification_preferences" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE TABLE notifications (
        "Id" uuid NOT NULL,
        "RecipientPlayerId" uuid NOT NULL,
        "Type" integer NOT NULL,
        "Title" text NOT NULL,
        "Body" text NOT NULL,
        "PayloadJson" text,
        "IsRead" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "ReadAt" timestamp with time zone,
        CONSTRAINT "PK_notifications" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE TABLE player_blocks (
        "Id" uuid NOT NULL,
        "BlockerId" uuid NOT NULL,
        "BlockedId" uuid NOT NULL,
        "Reason" text NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_player_blocks" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE TABLE player_follows (
        "Id" uuid NOT NULL,
        "FollowerId" uuid NOT NULL,
        "FolloweeId" uuid NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_player_follows" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE TABLE player_reports (
        "Id" uuid NOT NULL,
        "ReporterPlayerId" uuid NOT NULL,
        "TargetPlayerId" uuid NOT NULL,
        "Category" integer NOT NULL,
        "Description" text NOT NULL,
        "EvidenceJson" text,
        "Status" integer NOT NULL,
        "ReviewedByAccountId" uuid,
        "ResolutionNotes" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "ResolvedAt" timestamp with time zone,
        CONSTRAINT "PK_player_reports" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE TABLE player_trades (
        "Id" uuid NOT NULL,
        "InitiatorPlayerId" uuid NOT NULL,
        "TargetPlayerId" uuid NOT NULL,
        "OfferedCredits" bigint NOT NULL,
        "RequestedCredits" bigint NOT NULL,
        "Status" integer NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CompletedAt" timestamp with time zone,
        CONSTRAINT "PK_player_trades" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE TABLE quest_definitions (
        "Id" uuid NOT NULL,
        "Code" text NOT NULL,
        "Title" text NOT NULL,
        "Description" text NOT NULL,
        "ZoneId" text NOT NULL,
        "GiverNpcId" uuid,
        "TargetCount" integer NOT NULL,
        "RewardCredits" bigint NOT NULL,
        "RewardXp" bigint NOT NULL,
        "RewardReputation" integer NOT NULL,
        "RequiredLevel" integer NOT NULL,
        "IsRepeatable" boolean NOT NULL,
        CONSTRAINT "PK_quest_definitions" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE TABLE security_audit_logs (
        "Id" uuid NOT NULL,
        "AccountId" uuid,
        "EventType" text NOT NULL,
        "Severity" text NOT NULL,
        "IpAddress" text,
        "UserAgent" text,
        "DetailsJson" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_security_audit_logs" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE TABLE world_interaction_logs (
        "Id" uuid NOT NULL,
        "PlayerId" uuid NOT NULL,
        "NpcId" uuid,
        "ZoneId" text NOT NULL,
        "Action" integer NOT NULL,
        "CreditsDelta" bigint NOT NULL,
        "XpAwarded" bigint NOT NULL,
        "Details" text NOT NULL,
        "OccurredAt" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_world_interaction_logs" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE TABLE world_items (
        "Id" uuid NOT NULL,
        "Code" text NOT NULL,
        "Name" text NOT NULL,
        "Description" text NOT NULL,
        "Category" text NOT NULL,
        "PriceCredits" bigint NOT NULL,
        "IsConsumable" boolean NOT NULL,
        "IsTradable" boolean NOT NULL,
        "EnergyRestore" real NOT NULL,
        "HungerRestore" real NOT NULL,
        "MoodBoost" real NOT NULL,
        CONSTRAINT "PK_world_items" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE TABLE world_zones (
        "Id" character varying(64) NOT NULL,
        "Name" text NOT NULL,
        "DistrictArea" integer NOT NULL,
        "ZoneType" integer NOT NULL,
        "Description" text NOT NULL,
        "BoundsMinX" real NOT NULL,
        "BoundsMinZ" real NOT NULL,
        "BoundsMaxX" real NOT NULL,
        "BoundsMaxZ" real NOT NULL,
        "DefaultSpawnX" real NOT NULL,
        "DefaultSpawnY" real NOT NULL,
        "DefaultSpawnZ" real NOT NULL,
        "IsSafeZone" boolean NOT NULL,
        CONSTRAINT "PK_world_zones" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE TABLE player_profiles (
        "Id" uuid NOT NULL,
        "AccountId" uuid NOT NULL,
        "DisplayName" character varying(64) NOT NULL,
        "Bio" text NOT NULL,
        "Department" text NOT NULL,
        "AcademicYear" integer NOT NULL,
        "Level" integer NOT NULL,
        "ExperiencePoints" bigint NOT NULL,
        "ReputationScore" integer NOT NULL,
        "AcademicStanding" text NOT NULL,
        "HomeZoneId" character varying(64) NOT NULL,
        "CurrentTitle" text NOT NULL,
        "QuestsCompleted" integer NOT NULL,
        "GigsCompleted" integer NOT NULL,
        "DistanceTraveledMeters" double precision NOT NULL,
        "PrivacySettingsJson" text NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_player_profiles" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_player_profiles_accounts_AccountId" FOREIGN KEY ("AccountId") REFERENCES accounts ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE TABLE refresh_tokens (
        "Id" uuid NOT NULL,
        "AccountId" uuid NOT NULL,
        "TokenHash" character varying(128) NOT NULL,
        "DeviceInfo" text NOT NULL,
        "IpAddress" text,
        "ExpiresAt" timestamp with time zone NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "RevokedAt" timestamp with time zone,
        "ReplacedByTokenHash" text,
        CONSTRAINT "PK_refresh_tokens" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_refresh_tokens_accounts_AccountId" FOREIGN KEY ("AccountId") REFERENCES accounts ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE TABLE university_verification_requests (
        "Id" uuid NOT NULL,
        "AccountId" uuid NOT NULL,
        "UniversityEmail" text NOT NULL,
        "StudentIdNumber" text NOT NULL,
        "VerificationCodeHash" text NOT NULL,
        "IsVerified" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "ExpiresAt" timestamp with time zone NOT NULL,
        "VerifiedAt" timestamp with time zone,
        CONSTRAINT "PK_university_verification_requests" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_university_verification_requests_accounts_AccountId" FOREIGN KEY ("AccountId") REFERENCES accounts ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE TABLE chat_channels (
        "Id" uuid NOT NULL,
        "Type" integer NOT NULL,
        "Name" text NOT NULL,
        "CommunityId" uuid,
        "SessionId" uuid,
        "ZoneId" text,
        "DirectPairKey" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_chat_channels" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_chat_channels_communities_CommunityId" FOREIGN KEY ("CommunityId") REFERENCES communities ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE TABLE community_members (
        "Id" uuid NOT NULL,
        "CommunityId" uuid NOT NULL,
        "PlayerId" uuid NOT NULL,
        "Role" integer NOT NULL,
        "JoinedAt" timestamp with time zone NOT NULL,
        "MutedUntil" timestamp with time zone,
        CONSTRAINT "PK_community_members" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_community_members_communities_CommunityId" FOREIGN KEY ("CommunityId") REFERENCES communities ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE TABLE multiplayer_sessions (
        "Id" uuid NOT NULL,
        "SessionCode" character varying(32) NOT NULL,
        "Name" text NOT NULL,
        "WorldShard" text NOT NULL,
        "Mode" integer NOT NULL,
        "Visibility" integer NOT NULL,
        "Status" integer NOT NULL,
        "ServerNodeId" uuid,
        "HostPlayerId" uuid,
        "MaxPlayers" integer NOT NULL,
        "CurrentPlayerCount" integer NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "EndedAt" timestamp with time zone,
        CONSTRAINT "PK_multiplayer_sessions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_multiplayer_sessions_dedicated_server_nodes_ServerNodeId" FOREIGN KEY ("ServerNodeId") REFERENCES dedicated_server_nodes ("Id") ON DELETE SET NULL
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE TABLE trade_items (
        "Id" uuid NOT NULL,
        "TradeId" uuid NOT NULL,
        "OwnerPlayerId" uuid NOT NULL,
        "PlayerInventoryItemId" uuid NOT NULL,
        "Quantity" integer NOT NULL,
        CONSTRAINT "PK_trade_items" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_trade_items_player_trades_TradeId" FOREIGN KEY ("TradeId") REFERENCES player_trades ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE TABLE player_quests (
        "Id" uuid NOT NULL,
        "PlayerId" uuid NOT NULL,
        "QuestId" uuid NOT NULL,
        "Status" integer NOT NULL,
        "Progress" integer NOT NULL,
        "AcceptedAt" timestamp with time zone NOT NULL,
        "CompletedAt" timestamp with time zone,
        CONSTRAINT "PK_player_quests" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_player_quests_quest_definitions_QuestId" FOREIGN KEY ("QuestId") REFERENCES quest_definitions ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE TABLE shop_listings (
        "Id" uuid NOT NULL,
        "ZoneId" text NOT NULL,
        "NpcId" uuid,
        "ItemKind" integer NOT NULL,
        "ClothingItemId" uuid,
        "WorldItemId" uuid,
        "PriceCredits" bigint NOT NULL,
        "RemainingStock" integer,
        "IsActive" boolean NOT NULL,
        CONSTRAINT "PK_shop_listings" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_shop_listings_clothing_items_ClothingItemId" FOREIGN KEY ("ClothingItemId") REFERENCES clothing_items ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_shop_listings_world_items_WorldItemId" FOREIGN KEY ("WorldItemId") REFERENCES world_items ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE TABLE npc_definitions (
        "Id" uuid NOT NULL,
        "Code" text NOT NULL,
        "Name" text NOT NULL,
        "Role" integer NOT NULL,
        "ZoneId" character varying(64) NOT NULL,
        "DefaultPosX" real NOT NULL,
        "DefaultPosY" real NOT NULL,
        "DefaultPosZ" real NOT NULL,
        "PrefabKey" text NOT NULL,
        "GreetingLine" text NOT NULL,
        "DialogueJson" text NOT NULL,
        "ScheduleJson" text NOT NULL,
        "WorkShiftWageCredits" bigint NOT NULL,
        "WorkShiftXp" bigint NOT NULL,
        CONSTRAINT "PK_npc_definitions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_npc_definitions_world_zones_ZoneId" FOREIGN KEY ("ZoneId") REFERENCES world_zones ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE TABLE world_landmarks (
        "Id" uuid NOT NULL,
        "ZoneId" character varying(64) NOT NULL,
        "Code" text NOT NULL,
        "Name" text NOT NULL,
        "Category" text NOT NULL,
        "PosX" real NOT NULL,
        "PosY" real NOT NULL,
        "PosZ" real NOT NULL,
        "InteractionRadius" real NOT NULL,
        "AvailableActionsJson" text NOT NULL,
        CONSTRAINT "PK_world_landmarks" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_world_landmarks_world_zones_ZoneId" FOREIGN KEY ("ZoneId") REFERENCES world_zones ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE TABLE avatar_customizations (
        "Id" uuid NOT NULL,
        "PlayerId" uuid NOT NULL,
        "BodyType" integer NOT NULL,
        "HeightScale" real NOT NULL,
        "SkinToneHex" text NOT NULL,
        "FacePresetId" text NOT NULL,
        "EyeStyleId" text NOT NULL,
        "EyeColorHex" text NOT NULL,
        "EyebrowStyleId" text NOT NULL,
        "HairStyleId" text NOT NULL,
        "HairColorHex" text NOT NULL,
        "FacialHairStyleId" text NOT NULL,
        "VoicePitch" real NOT NULL,
        "AnimationStyleId" text NOT NULL,
        "CustomSlidersJson" text NOT NULL,
        "UpdatedAt" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_avatar_customizations" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_avatar_customizations_player_profiles_PlayerId" FOREIGN KEY ("PlayerId") REFERENCES player_profiles ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE TABLE player_inventory (
        "Id" uuid NOT NULL,
        "PlayerId" uuid NOT NULL,
        "ItemKind" integer NOT NULL,
        "ClothingItemId" uuid,
        "WorldItemId" uuid,
        "Quantity" integer NOT NULL,
        "CustomColorHex" text,
        "AcquiredSource" text NOT NULL,
        "IsLocked" boolean NOT NULL,
        "AcquiredAt" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_player_inventory" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_player_inventory_clothing_items_ClothingItemId" FOREIGN KEY ("ClothingItemId") REFERENCES clothing_items ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_player_inventory_player_profiles_PlayerId" FOREIGN KEY ("PlayerId") REFERENCES player_profiles ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_player_inventory_world_items_WorldItemId" FOREIGN KEY ("WorldItemId") REFERENCES world_items ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE TABLE player_state_checkpoints (
        "Id" uuid NOT NULL,
        "PlayerId" uuid NOT NULL,
        "LastZoneId" text NOT NULL,
        "PosX" real NOT NULL,
        "PosY" real NOT NULL,
        "PosZ" real NOT NULL,
        "RotationY" real NOT NULL,
        "Health" real NOT NULL,
        "Energy" real NOT NULL,
        "Hunger" real NOT NULL,
        "Mood" real NOT NULL,
        "SavedAt" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_player_state_checkpoints" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_player_state_checkpoints_player_profiles_PlayerId" FOREIGN KEY ("PlayerId") REFERENCES player_profiles ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE TABLE player_wallets (
        "Id" uuid NOT NULL,
        "PlayerId" uuid NOT NULL,
        "CreditsBalance" bigint NOT NULL,
        "TokensBalance" bigint NOT NULL,
        "DailyEarnedCredits" bigint NOT NULL,
        "DailyResetAt" timestamp with time zone NOT NULL,
        "Version" integer NOT NULL,
        "UpdatedAt" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_player_wallets" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_player_wallets_player_profiles_PlayerId" FOREIGN KEY ("PlayerId") REFERENCES player_profiles ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE TABLE chat_messages (
        "Id" uuid NOT NULL,
        "ChannelId" uuid NOT NULL,
        "SenderId" uuid NOT NULL,
        "SenderDisplayName" text NOT NULL,
        "Content" text NOT NULL,
        "MessageType" integer NOT NULL,
        "ReplyToMessageId" uuid,
        "IsDeleted" boolean NOT NULL,
        "EditedAt" timestamp with time zone,
        "CreatedAt" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_chat_messages" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_chat_messages_chat_channels_ChannelId" FOREIGN KEY ("ChannelId") REFERENCES chat_channels ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE TABLE session_participants (
        "Id" uuid NOT NULL,
        "SessionId" uuid NOT NULL,
        "PlayerId" uuid NOT NULL,
        "JoinTicketId" text NOT NULL,
        "IsConnected" boolean NOT NULL,
        "JoinedAt" timestamp with time zone NOT NULL,
        "LeftAt" timestamp with time zone,
        "DisconnectReason" text,
        CONSTRAINT "PK_session_participants" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_session_participants_multiplayer_sessions_SessionId" FOREIGN KEY ("SessionId") REFERENCES multiplayer_sessions ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE TABLE equipped_items (
        "Id" uuid NOT NULL,
        "PlayerId" uuid NOT NULL,
        "Slot" integer NOT NULL,
        "PlayerInventoryItemId" uuid NOT NULL,
        "ClothingItemId" uuid NOT NULL,
        "EquippedColorHex" text NOT NULL,
        "EquippedAt" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_equipped_items" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_equipped_items_clothing_items_ClothingItemId" FOREIGN KEY ("ClothingItemId") REFERENCES clothing_items ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_equipped_items_player_inventory_PlayerInventoryItemId" FOREIGN KEY ("PlayerInventoryItemId") REFERENCES player_inventory ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_equipped_items_player_profiles_PlayerId" FOREIGN KEY ("PlayerId") REFERENCES player_profiles ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE TABLE wallet_transactions (
        "Id" uuid NOT NULL,
        "WalletId" uuid NOT NULL,
        "PlayerId" uuid NOT NULL,
        "CurrencyType" integer NOT NULL,
        "Amount" bigint NOT NULL,
        "BalanceAfter" bigint NOT NULL,
        "TransactionType" integer NOT NULL,
        "ReferenceId" text,
        "IdempotencyKey" text,
        "Description" text NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_wallet_transactions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_wallet_transactions_player_wallets_WalletId" FOREIGN KEY ("WalletId") REFERENCES player_wallets ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE UNIQUE INDEX "IX_accounts_NormalizedEmail" ON accounts ("NormalizedEmail");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE UNIQUE INDEX "IX_accounts_NormalizedUsername" ON accounts ("NormalizedUsername");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE INDEX "IX_analytics_events_EventName_OccurredAt" ON analytics_events ("EventName", "OccurredAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE INDEX "IX_analytics_events_ZoneId_OccurredAt" ON analytics_events ("ZoneId", "OccurredAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE UNIQUE INDEX "IX_avatar_customizations_PlayerId" ON avatar_customizations ("PlayerId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE UNIQUE INDEX "IX_banned_terms_Term" ON banned_terms ("Term");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE INDEX "IX_chat_channels_CommunityId" ON chat_channels ("CommunityId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE UNIQUE INDEX "IX_chat_channels_DirectPairKey" ON chat_channels ("DirectPairKey") WHERE "DirectPairKey" IS NOT NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE INDEX "IX_chat_messages_ChannelId_CreatedAt" ON chat_messages ("ChannelId", "CreatedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE UNIQUE INDEX "IX_clothing_items_Code" ON clothing_items ("Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE UNIQUE INDEX "IX_communities_Slug" ON communities ("Slug");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE UNIQUE INDEX "IX_community_members_CommunityId_PlayerId" ON community_members ("CommunityId", "PlayerId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE UNIQUE INDEX "IX_dedicated_server_nodes_ServerKey" ON dedicated_server_nodes ("ServerKey");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE INDEX "IX_equipped_items_ClothingItemId" ON equipped_items ("ClothingItemId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE UNIQUE INDEX "IX_equipped_items_PlayerId_Slot" ON equipped_items ("PlayerId", "Slot");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE UNIQUE INDEX "IX_equipped_items_PlayerInventoryItemId" ON equipped_items ("PlayerInventoryItemId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE UNIQUE INDEX "IX_friendships_NormalizedPairKey" ON friendships ("NormalizedPairKey");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE INDEX "IX_moderation_actions_TargetAccountId_IsActive" ON moderation_actions ("TargetAccountId", "IsActive");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE INDEX "IX_multiplayer_sessions_ServerNodeId" ON multiplayer_sessions ("ServerNodeId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE UNIQUE INDEX "IX_multiplayer_sessions_SessionCode" ON multiplayer_sessions ("SessionCode");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE UNIQUE INDEX "IX_notification_preferences_PlayerId" ON notification_preferences ("PlayerId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE INDEX "IX_notifications_RecipientPlayerId_IsRead_CreatedAt" ON notifications ("RecipientPlayerId", "IsRead", "CreatedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE UNIQUE INDEX "IX_npc_definitions_Code" ON npc_definitions ("Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE INDEX "IX_npc_definitions_ZoneId" ON npc_definitions ("ZoneId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE UNIQUE INDEX "IX_player_blocks_BlockerId_BlockedId" ON player_blocks ("BlockerId", "BlockedId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE UNIQUE INDEX "IX_player_follows_FollowerId_FolloweeId" ON player_follows ("FollowerId", "FolloweeId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE INDEX "IX_player_inventory_ClothingItemId" ON player_inventory ("ClothingItemId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE INDEX "IX_player_inventory_PlayerId_ItemKind" ON player_inventory ("PlayerId", "ItemKind");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE INDEX "IX_player_inventory_WorldItemId" ON player_inventory ("WorldItemId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE UNIQUE INDEX "IX_player_profiles_AccountId" ON player_profiles ("AccountId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE INDEX "IX_player_quests_QuestId" ON player_quests ("QuestId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE INDEX "IX_player_reports_Status_CreatedAt" ON player_reports ("Status", "CreatedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE UNIQUE INDEX "IX_player_state_checkpoints_PlayerId" ON player_state_checkpoints ("PlayerId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE UNIQUE INDEX "IX_player_wallets_PlayerId" ON player_wallets ("PlayerId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE UNIQUE INDEX "IX_quest_definitions_Code" ON quest_definitions ("Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE INDEX "IX_refresh_tokens_AccountId" ON refresh_tokens ("AccountId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE UNIQUE INDEX "IX_refresh_tokens_TokenHash" ON refresh_tokens ("TokenHash");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE INDEX "IX_security_audit_logs_EventType_CreatedAt" ON security_audit_logs ("EventType", "CreatedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE UNIQUE INDEX "IX_session_participants_JoinTicketId" ON session_participants ("JoinTicketId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE INDEX "IX_session_participants_SessionId" ON session_participants ("SessionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE INDEX "IX_shop_listings_ClothingItemId" ON shop_listings ("ClothingItemId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE INDEX "IX_shop_listings_WorldItemId" ON shop_listings ("WorldItemId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE INDEX "IX_trade_items_TradeId" ON trade_items ("TradeId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE INDEX "IX_university_verification_requests_AccountId" ON university_verification_requests ("AccountId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE INDEX "IX_wallet_transactions_PlayerId_CreatedAt" ON wallet_transactions ("PlayerId", "CreatedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE UNIQUE INDEX "IX_wallet_transactions_PlayerId_IdempotencyKey" ON wallet_transactions ("PlayerId", "IdempotencyKey") WHERE "IdempotencyKey" IS NOT NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE INDEX "IX_wallet_transactions_WalletId" ON wallet_transactions ("WalletId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE INDEX "IX_world_interaction_logs_PlayerId_OccurredAt" ON world_interaction_logs ("PlayerId", "OccurredAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE UNIQUE INDEX "IX_world_items_Code" ON world_items ("Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE UNIQUE INDEX "IX_world_landmarks_Code" ON world_landmarks ("Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    CREATE INDEX "IX_world_landmarks_ZoneId" ON world_landmarks ("ZoneId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213102351_InitialSchema') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261213102351_InitialSchema', '9.0.5');
    END IF;
END $EF$;
COMMIT;

