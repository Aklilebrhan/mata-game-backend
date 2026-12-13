using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mata.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "accounts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Username = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    NormalizedUsername = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    NormalizedEmail = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    PasswordHash = table.Column<string>(type: "text", nullable: false),
                    Role = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    UniversityVerified = table.Column<bool>(type: "boolean", nullable: false),
                    UniversityEmail = table.Column<string>(type: "text", nullable: true),
                    StudentIdNumber = table.Column<string>(type: "text", nullable: true),
                    CampusAffiliation = table.Column<int>(type: "integer", nullable: false),
                    MutedUntil = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    SuspendedUntil = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastLoginAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_accounts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "analytics_events",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EventName = table.Column<string>(type: "text", nullable: false),
                    PlayerId = table.Column<Guid>(type: "uuid", nullable: true),
                    SessionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ZoneId = table.Column<string>(type: "text", nullable: true),
                    PropertiesJson = table.Column<string>(type: "text", nullable: true),
                    DurationMs = table.Column<int>(type: "integer", nullable: true),
                    OccurredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_analytics_events", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "banned_terms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Term = table.Column<string>(type: "text", nullable: false),
                    Severity = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_banned_terms", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "clothing_items",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    Category = table.Column<int>(type: "integer", nullable: false),
                    Slot = table.Column<int>(type: "integer", nullable: false),
                    PrefabAssetKey = table.Column<string>(type: "text", nullable: false),
                    MaterialVariant = table.Column<string>(type: "text", nullable: false),
                    DefaultColorHex = table.Column<string>(type: "text", nullable: false),
                    SupportsColorTint = table.Column<bool>(type: "boolean", nullable: false),
                    Rarity = table.Column<int>(type: "integer", nullable: false),
                    PriceCredits = table.Column<long>(type: "bigint", nullable: false),
                    RequiredLevel = table.Column<int>(type: "integer", nullable: false),
                    IsTradable = table.Column<bool>(type: "boolean", nullable: false),
                    IsStarterItem = table.Column<bool>(type: "boolean", nullable: false),
                    MetadataJson = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_clothing_items", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "communities",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Slug = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    Category = table.Column<int>(type: "integer", nullable: false),
                    HomeZoneId = table.Column<string>(type: "text", nullable: false),
                    Visibility = table.Column<int>(type: "integer", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    MemberCount = table.Column<int>(type: "integer", nullable: false),
                    MaxMembers = table.Column<int>(type: "integer", nullable: false),
                    BadgeIconKey = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_communities", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "dedicated_server_nodes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ServerKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Region = table.Column<string>(type: "text", nullable: false),
                    ZoneScope = table.Column<string>(type: "text", nullable: false),
                    PublicHost = table.Column<string>(type: "text", nullable: false),
                    UdpPort = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CurrentPlayers = table.Column<int>(type: "integer", nullable: false),
                    MaxPlayers = table.Column<int>(type: "integer", nullable: false),
                    ServerVersion = table.Column<string>(type: "text", nullable: false),
                    RegisteredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastHeartbeatAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dedicated_server_nodes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "friendships",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RequesterId = table.Column<Guid>(type: "uuid", nullable: false),
                    AddresseeId = table.Column<Guid>(type: "uuid", nullable: false),
                    NormalizedPairKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RespondedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_friendships", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "moderation_actions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    IssuedByAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActionType = table.Column<int>(type: "integer", nullable: false),
                    Reason = table.Column<string>(type: "text", nullable: false),
                    StartsAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    RevokedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_moderation_actions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "notification_preferences",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PlayerId = table.Column<Guid>(type: "uuid", nullable: false),
                    EnableInGameToasts = table.Column<bool>(type: "boolean", nullable: false),
                    EnableFriendAlerts = table.Column<bool>(type: "boolean", nullable: false),
                    EnableChatAlerts = table.Column<bool>(type: "boolean", nullable: false),
                    EnableEconomyAlerts = table.Column<bool>(type: "boolean", nullable: false),
                    EnableCampusEvents = table.Column<bool>(type: "boolean", nullable: false),
                    MuteAllUntil = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notification_preferences", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "notifications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RecipientPlayerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    Title = table.Column<string>(type: "text", nullable: false),
                    Body = table.Column<string>(type: "text", nullable: false),
                    PayloadJson = table.Column<string>(type: "text", nullable: true),
                    IsRead = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ReadAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notifications", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "player_blocks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BlockerId = table.Column<Guid>(type: "uuid", nullable: false),
                    BlockedId = table.Column<Guid>(type: "uuid", nullable: false),
                    Reason = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_player_blocks", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "player_follows",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FollowerId = table.Column<Guid>(type: "uuid", nullable: false),
                    FolloweeId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_player_follows", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "player_reports",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReporterPlayerId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetPlayerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Category = table.Column<int>(type: "integer", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    EvidenceJson = table.Column<string>(type: "text", nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    ReviewedByAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    ResolutionNotes = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ResolvedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_player_reports", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "player_trades",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    InitiatorPlayerId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetPlayerId = table.Column<Guid>(type: "uuid", nullable: false),
                    OfferedCredits = table.Column<long>(type: "bigint", nullable: false),
                    RequestedCredits = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_player_trades", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "quest_definitions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "text", nullable: false),
                    Title = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    ZoneId = table.Column<string>(type: "text", nullable: false),
                    GiverNpcId = table.Column<Guid>(type: "uuid", nullable: true),
                    TargetCount = table.Column<int>(type: "integer", nullable: false),
                    RewardCredits = table.Column<long>(type: "bigint", nullable: false),
                    RewardXp = table.Column<long>(type: "bigint", nullable: false),
                    RewardReputation = table.Column<int>(type: "integer", nullable: false),
                    RequiredLevel = table.Column<int>(type: "integer", nullable: false),
                    IsRepeatable = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_quest_definitions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "security_audit_logs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    EventType = table.Column<string>(type: "text", nullable: false),
                    Severity = table.Column<string>(type: "text", nullable: false),
                    IpAddress = table.Column<string>(type: "text", nullable: true),
                    UserAgent = table.Column<string>(type: "text", nullable: true),
                    DetailsJson = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_security_audit_logs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "world_interaction_logs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PlayerId = table.Column<Guid>(type: "uuid", nullable: false),
                    NpcId = table.Column<Guid>(type: "uuid", nullable: true),
                    ZoneId = table.Column<string>(type: "text", nullable: false),
                    Action = table.Column<int>(type: "integer", nullable: false),
                    CreditsDelta = table.Column<long>(type: "bigint", nullable: false),
                    XpAwarded = table.Column<long>(type: "bigint", nullable: false),
                    Details = table.Column<string>(type: "text", nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_world_interaction_logs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "world_items",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    Category = table.Column<string>(type: "text", nullable: false),
                    PriceCredits = table.Column<long>(type: "bigint", nullable: false),
                    IsConsumable = table.Column<bool>(type: "boolean", nullable: false),
                    IsTradable = table.Column<bool>(type: "boolean", nullable: false),
                    EnergyRestore = table.Column<float>(type: "real", nullable: false),
                    HungerRestore = table.Column<float>(type: "real", nullable: false),
                    MoodBoost = table.Column<float>(type: "real", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_world_items", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "world_zones",
                columns: table => new
                {
                    Id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    DistrictArea = table.Column<int>(type: "integer", nullable: false),
                    ZoneType = table.Column<int>(type: "integer", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    BoundsMinX = table.Column<float>(type: "real", nullable: false),
                    BoundsMinZ = table.Column<float>(type: "real", nullable: false),
                    BoundsMaxX = table.Column<float>(type: "real", nullable: false),
                    BoundsMaxZ = table.Column<float>(type: "real", nullable: false),
                    DefaultSpawnX = table.Column<float>(type: "real", nullable: false),
                    DefaultSpawnY = table.Column<float>(type: "real", nullable: false),
                    DefaultSpawnZ = table.Column<float>(type: "real", nullable: false),
                    IsSafeZone = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_world_zones", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "player_profiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Bio = table.Column<string>(type: "text", nullable: false),
                    Department = table.Column<string>(type: "text", nullable: false),
                    AcademicYear = table.Column<int>(type: "integer", nullable: false),
                    Level = table.Column<int>(type: "integer", nullable: false),
                    ExperiencePoints = table.Column<long>(type: "bigint", nullable: false),
                    ReputationScore = table.Column<int>(type: "integer", nullable: false),
                    AcademicStanding = table.Column<string>(type: "text", nullable: false),
                    HomeZoneId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CurrentTitle = table.Column<string>(type: "text", nullable: false),
                    QuestsCompleted = table.Column<int>(type: "integer", nullable: false),
                    GigsCompleted = table.Column<int>(type: "integer", nullable: false),
                    DistanceTraveledMeters = table.Column<double>(type: "double precision", nullable: false),
                    PrivacySettingsJson = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_player_profiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_player_profiles_accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "refresh_tokens",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    TokenHash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    DeviceInfo = table.Column<string>(type: "text", nullable: false),
                    IpAddress = table.Column<string>(type: "text", nullable: true),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RevokedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ReplacedByTokenHash = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_refresh_tokens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_refresh_tokens_accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "university_verification_requests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    UniversityEmail = table.Column<string>(type: "text", nullable: false),
                    StudentIdNumber = table.Column<string>(type: "text", nullable: false),
                    VerificationCodeHash = table.Column<string>(type: "text", nullable: false),
                    IsVerified = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    VerifiedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_university_verification_requests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_university_verification_requests_accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "chat_channels",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    CommunityId = table.Column<Guid>(type: "uuid", nullable: true),
                    SessionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ZoneId = table.Column<string>(type: "text", nullable: true),
                    DirectPairKey = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_chat_channels", x => x.Id);
                    table.ForeignKey(
                        name: "FK_chat_channels_communities_CommunityId",
                        column: x => x.CommunityId,
                        principalTable: "communities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "community_members",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CommunityId = table.Column<Guid>(type: "uuid", nullable: false),
                    PlayerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Role = table.Column<int>(type: "integer", nullable: false),
                    JoinedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    MutedUntil = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_community_members", x => x.Id);
                    table.ForeignKey(
                        name: "FK_community_members_communities_CommunityId",
                        column: x => x.CommunityId,
                        principalTable: "communities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "multiplayer_sessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SessionCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    WorldShard = table.Column<string>(type: "text", nullable: false),
                    Mode = table.Column<int>(type: "integer", nullable: false),
                    Visibility = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    ServerNodeId = table.Column<Guid>(type: "uuid", nullable: true),
                    HostPlayerId = table.Column<Guid>(type: "uuid", nullable: true),
                    MaxPlayers = table.Column<int>(type: "integer", nullable: false),
                    CurrentPlayerCount = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    EndedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_multiplayer_sessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_multiplayer_sessions_dedicated_server_nodes_ServerNodeId",
                        column: x => x.ServerNodeId,
                        principalTable: "dedicated_server_nodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "trade_items",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TradeId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerPlayerId = table.Column<Guid>(type: "uuid", nullable: false),
                    PlayerInventoryItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    Quantity = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_trade_items", x => x.Id);
                    table.ForeignKey(
                        name: "FK_trade_items_player_trades_TradeId",
                        column: x => x.TradeId,
                        principalTable: "player_trades",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "player_quests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PlayerId = table.Column<Guid>(type: "uuid", nullable: false),
                    QuestId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    Progress = table.Column<int>(type: "integer", nullable: false),
                    AcceptedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_player_quests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_player_quests_quest_definitions_QuestId",
                        column: x => x.QuestId,
                        principalTable: "quest_definitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "shop_listings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ZoneId = table.Column<string>(type: "text", nullable: false),
                    NpcId = table.Column<Guid>(type: "uuid", nullable: true),
                    ItemKind = table.Column<int>(type: "integer", nullable: false),
                    ClothingItemId = table.Column<Guid>(type: "uuid", nullable: true),
                    WorldItemId = table.Column<Guid>(type: "uuid", nullable: true),
                    PriceCredits = table.Column<long>(type: "bigint", nullable: false),
                    RemainingStock = table.Column<int>(type: "integer", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_shop_listings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_shop_listings_clothing_items_ClothingItemId",
                        column: x => x.ClothingItemId,
                        principalTable: "clothing_items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_shop_listings_world_items_WorldItemId",
                        column: x => x.WorldItemId,
                        principalTable: "world_items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "npc_definitions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Role = table.Column<int>(type: "integer", nullable: false),
                    ZoneId = table.Column<string>(type: "character varying(64)", nullable: false),
                    DefaultPosX = table.Column<float>(type: "real", nullable: false),
                    DefaultPosY = table.Column<float>(type: "real", nullable: false),
                    DefaultPosZ = table.Column<float>(type: "real", nullable: false),
                    PrefabKey = table.Column<string>(type: "text", nullable: false),
                    GreetingLine = table.Column<string>(type: "text", nullable: false),
                    DialogueJson = table.Column<string>(type: "text", nullable: false),
                    ScheduleJson = table.Column<string>(type: "text", nullable: false),
                    WorkShiftWageCredits = table.Column<long>(type: "bigint", nullable: false),
                    WorkShiftXp = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_npc_definitions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_npc_definitions_world_zones_ZoneId",
                        column: x => x.ZoneId,
                        principalTable: "world_zones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "world_landmarks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ZoneId = table.Column<string>(type: "character varying(64)", nullable: false),
                    Code = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Category = table.Column<string>(type: "text", nullable: false),
                    PosX = table.Column<float>(type: "real", nullable: false),
                    PosY = table.Column<float>(type: "real", nullable: false),
                    PosZ = table.Column<float>(type: "real", nullable: false),
                    InteractionRadius = table.Column<float>(type: "real", nullable: false),
                    AvailableActionsJson = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_world_landmarks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_world_landmarks_world_zones_ZoneId",
                        column: x => x.ZoneId,
                        principalTable: "world_zones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "avatar_customizations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PlayerId = table.Column<Guid>(type: "uuid", nullable: false),
                    BodyType = table.Column<int>(type: "integer", nullable: false),
                    HeightScale = table.Column<float>(type: "real", nullable: false),
                    SkinToneHex = table.Column<string>(type: "text", nullable: false),
                    FacePresetId = table.Column<string>(type: "text", nullable: false),
                    EyeStyleId = table.Column<string>(type: "text", nullable: false),
                    EyeColorHex = table.Column<string>(type: "text", nullable: false),
                    EyebrowStyleId = table.Column<string>(type: "text", nullable: false),
                    HairStyleId = table.Column<string>(type: "text", nullable: false),
                    HairColorHex = table.Column<string>(type: "text", nullable: false),
                    FacialHairStyleId = table.Column<string>(type: "text", nullable: false),
                    VoicePitch = table.Column<float>(type: "real", nullable: false),
                    AnimationStyleId = table.Column<string>(type: "text", nullable: false),
                    CustomSlidersJson = table.Column<string>(type: "text", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_avatar_customizations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_avatar_customizations_player_profiles_PlayerId",
                        column: x => x.PlayerId,
                        principalTable: "player_profiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "player_inventory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PlayerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ItemKind = table.Column<int>(type: "integer", nullable: false),
                    ClothingItemId = table.Column<Guid>(type: "uuid", nullable: true),
                    WorldItemId = table.Column<Guid>(type: "uuid", nullable: true),
                    Quantity = table.Column<int>(type: "integer", nullable: false),
                    CustomColorHex = table.Column<string>(type: "text", nullable: true),
                    AcquiredSource = table.Column<string>(type: "text", nullable: false),
                    IsLocked = table.Column<bool>(type: "boolean", nullable: false),
                    AcquiredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_player_inventory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_player_inventory_clothing_items_ClothingItemId",
                        column: x => x.ClothingItemId,
                        principalTable: "clothing_items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_player_inventory_player_profiles_PlayerId",
                        column: x => x.PlayerId,
                        principalTable: "player_profiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_player_inventory_world_items_WorldItemId",
                        column: x => x.WorldItemId,
                        principalTable: "world_items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "player_state_checkpoints",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PlayerId = table.Column<Guid>(type: "uuid", nullable: false),
                    LastZoneId = table.Column<string>(type: "text", nullable: false),
                    PosX = table.Column<float>(type: "real", nullable: false),
                    PosY = table.Column<float>(type: "real", nullable: false),
                    PosZ = table.Column<float>(type: "real", nullable: false),
                    RotationY = table.Column<float>(type: "real", nullable: false),
                    Health = table.Column<float>(type: "real", nullable: false),
                    Energy = table.Column<float>(type: "real", nullable: false),
                    Hunger = table.Column<float>(type: "real", nullable: false),
                    Mood = table.Column<float>(type: "real", nullable: false),
                    SavedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_player_state_checkpoints", x => x.Id);
                    table.ForeignKey(
                        name: "FK_player_state_checkpoints_player_profiles_PlayerId",
                        column: x => x.PlayerId,
                        principalTable: "player_profiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "player_wallets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PlayerId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreditsBalance = table.Column<long>(type: "bigint", nullable: false),
                    TokensBalance = table.Column<long>(type: "bigint", nullable: false),
                    DailyEarnedCredits = table.Column<long>(type: "bigint", nullable: false),
                    DailyResetAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_player_wallets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_player_wallets_player_profiles_PlayerId",
                        column: x => x.PlayerId,
                        principalTable: "player_profiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "chat_messages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ChannelId = table.Column<Guid>(type: "uuid", nullable: false),
                    SenderId = table.Column<Guid>(type: "uuid", nullable: false),
                    SenderDisplayName = table.Column<string>(type: "text", nullable: false),
                    Content = table.Column<string>(type: "text", nullable: false),
                    MessageType = table.Column<int>(type: "integer", nullable: false),
                    ReplyToMessageId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    EditedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_chat_messages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_chat_messages_chat_channels_ChannelId",
                        column: x => x.ChannelId,
                        principalTable: "chat_channels",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "session_participants",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    PlayerId = table.Column<Guid>(type: "uuid", nullable: false),
                    JoinTicketId = table.Column<string>(type: "text", nullable: false),
                    IsConnected = table.Column<bool>(type: "boolean", nullable: false),
                    JoinedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LeftAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DisconnectReason = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_session_participants", x => x.Id);
                    table.ForeignKey(
                        name: "FK_session_participants_multiplayer_sessions_SessionId",
                        column: x => x.SessionId,
                        principalTable: "multiplayer_sessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "equipped_items",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PlayerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Slot = table.Column<int>(type: "integer", nullable: false),
                    PlayerInventoryItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    ClothingItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    EquippedColorHex = table.Column<string>(type: "text", nullable: false),
                    EquippedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_equipped_items", x => x.Id);
                    table.ForeignKey(
                        name: "FK_equipped_items_clothing_items_ClothingItemId",
                        column: x => x.ClothingItemId,
                        principalTable: "clothing_items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_equipped_items_player_inventory_PlayerInventoryItemId",
                        column: x => x.PlayerInventoryItemId,
                        principalTable: "player_inventory",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_equipped_items_player_profiles_PlayerId",
                        column: x => x.PlayerId,
                        principalTable: "player_profiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "wallet_transactions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WalletId = table.Column<Guid>(type: "uuid", nullable: false),
                    PlayerId = table.Column<Guid>(type: "uuid", nullable: false),
                    CurrencyType = table.Column<int>(type: "integer", nullable: false),
                    Amount = table.Column<long>(type: "bigint", nullable: false),
                    BalanceAfter = table.Column<long>(type: "bigint", nullable: false),
                    TransactionType = table.Column<int>(type: "integer", nullable: false),
                    ReferenceId = table.Column<string>(type: "text", nullable: true),
                    IdempotencyKey = table.Column<string>(type: "text", nullable: true),
                    Description = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wallet_transactions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_wallet_transactions_player_wallets_WalletId",
                        column: x => x.WalletId,
                        principalTable: "player_wallets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_accounts_NormalizedEmail",
                table: "accounts",
                column: "NormalizedEmail",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_accounts_NormalizedUsername",
                table: "accounts",
                column: "NormalizedUsername",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_analytics_events_EventName_OccurredAt",
                table: "analytics_events",
                columns: new[] { "EventName", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_analytics_events_ZoneId_OccurredAt",
                table: "analytics_events",
                columns: new[] { "ZoneId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_avatar_customizations_PlayerId",
                table: "avatar_customizations",
                column: "PlayerId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_banned_terms_Term",
                table: "banned_terms",
                column: "Term",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_chat_channels_CommunityId",
                table: "chat_channels",
                column: "CommunityId");

            migrationBuilder.CreateIndex(
                name: "IX_chat_channels_DirectPairKey",
                table: "chat_channels",
                column: "DirectPairKey",
                unique: true,
                filter: "\"DirectPairKey\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_chat_messages_ChannelId_CreatedAt",
                table: "chat_messages",
                columns: new[] { "ChannelId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_clothing_items_Code",
                table: "clothing_items",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_communities_Slug",
                table: "communities",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_community_members_CommunityId_PlayerId",
                table: "community_members",
                columns: new[] { "CommunityId", "PlayerId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_dedicated_server_nodes_ServerKey",
                table: "dedicated_server_nodes",
                column: "ServerKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_equipped_items_ClothingItemId",
                table: "equipped_items",
                column: "ClothingItemId");

            migrationBuilder.CreateIndex(
                name: "IX_equipped_items_PlayerId_Slot",
                table: "equipped_items",
                columns: new[] { "PlayerId", "Slot" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_equipped_items_PlayerInventoryItemId",
                table: "equipped_items",
                column: "PlayerInventoryItemId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_friendships_NormalizedPairKey",
                table: "friendships",
                column: "NormalizedPairKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_moderation_actions_TargetAccountId_IsActive",
                table: "moderation_actions",
                columns: new[] { "TargetAccountId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_multiplayer_sessions_ServerNodeId",
                table: "multiplayer_sessions",
                column: "ServerNodeId");

            migrationBuilder.CreateIndex(
                name: "IX_multiplayer_sessions_SessionCode",
                table: "multiplayer_sessions",
                column: "SessionCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_notification_preferences_PlayerId",
                table: "notification_preferences",
                column: "PlayerId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_notifications_RecipientPlayerId_IsRead_CreatedAt",
                table: "notifications",
                columns: new[] { "RecipientPlayerId", "IsRead", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_npc_definitions_Code",
                table: "npc_definitions",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_npc_definitions_ZoneId",
                table: "npc_definitions",
                column: "ZoneId");

            migrationBuilder.CreateIndex(
                name: "IX_player_blocks_BlockerId_BlockedId",
                table: "player_blocks",
                columns: new[] { "BlockerId", "BlockedId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_player_follows_FollowerId_FolloweeId",
                table: "player_follows",
                columns: new[] { "FollowerId", "FolloweeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_player_inventory_ClothingItemId",
                table: "player_inventory",
                column: "ClothingItemId");

            migrationBuilder.CreateIndex(
                name: "IX_player_inventory_PlayerId_ItemKind",
                table: "player_inventory",
                columns: new[] { "PlayerId", "ItemKind" });

            migrationBuilder.CreateIndex(
                name: "IX_player_inventory_WorldItemId",
                table: "player_inventory",
                column: "WorldItemId");

            migrationBuilder.CreateIndex(
                name: "IX_player_profiles_AccountId",
                table: "player_profiles",
                column: "AccountId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_player_quests_QuestId",
                table: "player_quests",
                column: "QuestId");

            migrationBuilder.CreateIndex(
                name: "IX_player_reports_Status_CreatedAt",
                table: "player_reports",
                columns: new[] { "Status", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_player_state_checkpoints_PlayerId",
                table: "player_state_checkpoints",
                column: "PlayerId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_player_wallets_PlayerId",
                table: "player_wallets",
                column: "PlayerId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_quest_definitions_Code",
                table: "quest_definitions",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_refresh_tokens_AccountId",
                table: "refresh_tokens",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_refresh_tokens_TokenHash",
                table: "refresh_tokens",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_security_audit_logs_EventType_CreatedAt",
                table: "security_audit_logs",
                columns: new[] { "EventType", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_session_participants_JoinTicketId",
                table: "session_participants",
                column: "JoinTicketId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_session_participants_SessionId",
                table: "session_participants",
                column: "SessionId");

            migrationBuilder.CreateIndex(
                name: "IX_shop_listings_ClothingItemId",
                table: "shop_listings",
                column: "ClothingItemId");

            migrationBuilder.CreateIndex(
                name: "IX_shop_listings_WorldItemId",
                table: "shop_listings",
                column: "WorldItemId");

            migrationBuilder.CreateIndex(
                name: "IX_trade_items_TradeId",
                table: "trade_items",
                column: "TradeId");

            migrationBuilder.CreateIndex(
                name: "IX_university_verification_requests_AccountId",
                table: "university_verification_requests",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_wallet_transactions_PlayerId_CreatedAt",
                table: "wallet_transactions",
                columns: new[] { "PlayerId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_wallet_transactions_PlayerId_IdempotencyKey",
                table: "wallet_transactions",
                columns: new[] { "PlayerId", "IdempotencyKey" },
                unique: true,
                filter: "\"IdempotencyKey\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_wallet_transactions_WalletId",
                table: "wallet_transactions",
                column: "WalletId");

            migrationBuilder.CreateIndex(
                name: "IX_world_interaction_logs_PlayerId_OccurredAt",
                table: "world_interaction_logs",
                columns: new[] { "PlayerId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_world_items_Code",
                table: "world_items",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_world_landmarks_Code",
                table: "world_landmarks",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_world_landmarks_ZoneId",
                table: "world_landmarks",
                column: "ZoneId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "analytics_events");

            migrationBuilder.DropTable(
                name: "avatar_customizations");

            migrationBuilder.DropTable(
                name: "banned_terms");

            migrationBuilder.DropTable(
                name: "chat_messages");

            migrationBuilder.DropTable(
                name: "community_members");

            migrationBuilder.DropTable(
                name: "equipped_items");

            migrationBuilder.DropTable(
                name: "friendships");

            migrationBuilder.DropTable(
                name: "moderation_actions");

            migrationBuilder.DropTable(
                name: "notification_preferences");

            migrationBuilder.DropTable(
                name: "notifications");

            migrationBuilder.DropTable(
                name: "npc_definitions");

            migrationBuilder.DropTable(
                name: "player_blocks");

            migrationBuilder.DropTable(
                name: "player_follows");

            migrationBuilder.DropTable(
                name: "player_quests");

            migrationBuilder.DropTable(
                name: "player_reports");

            migrationBuilder.DropTable(
                name: "player_state_checkpoints");

            migrationBuilder.DropTable(
                name: "refresh_tokens");

            migrationBuilder.DropTable(
                name: "security_audit_logs");

            migrationBuilder.DropTable(
                name: "session_participants");

            migrationBuilder.DropTable(
                name: "shop_listings");

            migrationBuilder.DropTable(
                name: "trade_items");

            migrationBuilder.DropTable(
                name: "university_verification_requests");

            migrationBuilder.DropTable(
                name: "wallet_transactions");

            migrationBuilder.DropTable(
                name: "world_interaction_logs");

            migrationBuilder.DropTable(
                name: "world_landmarks");

            migrationBuilder.DropTable(
                name: "chat_channels");

            migrationBuilder.DropTable(
                name: "player_inventory");

            migrationBuilder.DropTable(
                name: "quest_definitions");

            migrationBuilder.DropTable(
                name: "multiplayer_sessions");

            migrationBuilder.DropTable(
                name: "player_trades");

            migrationBuilder.DropTable(
                name: "player_wallets");

            migrationBuilder.DropTable(
                name: "world_zones");

            migrationBuilder.DropTable(
                name: "communities");

            migrationBuilder.DropTable(
                name: "clothing_items");

            migrationBuilder.DropTable(
                name: "world_items");

            migrationBuilder.DropTable(
                name: "dedicated_server_nodes");

            migrationBuilder.DropTable(
                name: "player_profiles");

            migrationBuilder.DropTable(
                name: "accounts");
        }
    }
}
