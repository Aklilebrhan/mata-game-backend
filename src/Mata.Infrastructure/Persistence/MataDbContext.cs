using System.Data;
using Mata.Application.Abstractions.Persistence;
using Mata.Domain.Entities.Accounts;
using Mata.Domain.Entities.Analytics;
using Mata.Domain.Entities.Avatars;
using Mata.Domain.Entities.Community;
using Mata.Domain.Entities.Economy;
using Mata.Domain.Entities.Moderation;
using Mata.Domain.Entities.Notifications;
using Mata.Domain.Entities.Profiles;
using Mata.Domain.Entities.Sessions;
using Mata.Domain.Entities.Social;
using Mata.Domain.Entities.World;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Mata.Infrastructure.Persistence;

public sealed class MataDbContext(DbContextOptions<MataDbContext> options) : DbContext(options), IMataDbContext
{
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<UniversityVerificationRequest> UniversityVerificationRequests => Set<UniversityVerificationRequest>();

    public DbSet<PlayerProfile> PlayerProfiles => Set<PlayerProfile>();
    public DbSet<PlayerStateCheckpoint> PlayerStateCheckpoints => Set<PlayerStateCheckpoint>();

    public DbSet<AvatarCustomization> AvatarCustomizations => Set<AvatarCustomization>();
    public DbSet<ClothingItem> ClothingItems => Set<ClothingItem>();
    public DbSet<PlayerInventoryItem> PlayerInventoryItems => Set<PlayerInventoryItem>();
    public DbSet<EquippedItem> EquippedItems => Set<EquippedItem>();

    public DbSet<DedicatedServerNode> DedicatedServerNodes => Set<DedicatedServerNode>();
    public DbSet<MultiplayerSession> MultiplayerSessions => Set<MultiplayerSession>();
    public DbSet<SessionParticipant> SessionParticipants => Set<SessionParticipant>();

    public DbSet<Friendship> Friendships => Set<Friendship>();
    public DbSet<PlayerBlock> PlayerBlocks => Set<PlayerBlock>();
    public DbSet<PlayerFollow> PlayerFollows => Set<PlayerFollow>();

    public DbSet<CommunityGroup> Communities => Set<CommunityGroup>();
    public DbSet<CommunityMember> CommunityMembers => Set<CommunityMember>();
    public DbSet<ChatChannel> ChatChannels => Set<ChatChannel>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();

    public DbSet<WorldZone> WorldZones => Set<WorldZone>();
    public DbSet<WorldLandmark> WorldLandmarks => Set<WorldLandmark>();
    public DbSet<NpcDefinition> NpcDefinitions => Set<NpcDefinition>();
    public DbSet<QuestDefinition> QuestDefinitions => Set<QuestDefinition>();
    public DbSet<PlayerQuest> PlayerQuests => Set<PlayerQuest>();
    public DbSet<WorldInteractionLog> WorldInteractionLogs => Set<WorldInteractionLog>();

    public DbSet<WorldItem> WorldItems => Set<WorldItem>();
    public DbSet<ShopListing> ShopListings => Set<ShopListing>();
    public DbSet<PlayerWallet> PlayerWallets => Set<PlayerWallet>();
    public DbSet<WalletTransaction> WalletTransactions => Set<WalletTransaction>();
    public DbSet<PlayerTrade> PlayerTrades => Set<PlayerTrade>();
    public DbSet<TradeItem> TradeItems => Set<TradeItem>();

    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<NotificationPreference> NotificationPreferences => Set<NotificationPreference>();

    public DbSet<PlayerReport> PlayerReports => Set<PlayerReport>();
    public DbSet<ModerationAction> ModerationActions => Set<ModerationAction>();
    public DbSet<SecurityAuditLog> SecurityAuditLogs => Set<SecurityAuditLog>();
    public DbSet<BannedTerm> BannedTerms => Set<BannedTerm>();

    public DbSet<AnalyticsEvent> AnalyticsEvents => Set<AnalyticsEvent>();

    public async Task<IAsyncDisposable> BeginTransactionAsync(
        IsolationLevel isolationLevel = IsolationLevel.ReadCommitted,
        CancellationToken cancellationToken = default)
    {
        if (Database.CurrentTransaction is not null)
            return new NoOpAsyncDisposable();

        if (Database.IsNpgsql())
            return await Database.BeginTransactionAsync(isolationLevel, cancellationToken);

        return await Database.BeginTransactionAsync(cancellationToken);
    }

    public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (Database.CurrentTransaction is not null)
            await Database.CurrentTransaction.CommitAsync(cancellationToken);
    }

    public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (Database.CurrentTransaction is not null)
            await Database.CurrentTransaction.RollbackAsync(cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Accounts
        modelBuilder.Entity<Account>(e =>
        {
            e.ToTable("accounts");
            e.HasKey(x => x.Id);
            e.Property(x => x.Username).HasMaxLength(32).IsRequired();
            e.Property(x => x.NormalizedUsername).HasMaxLength(32).IsRequired();
            e.Property(x => x.Email).HasMaxLength(256).IsRequired();
            e.Property(x => x.NormalizedEmail).HasMaxLength(256).IsRequired();
            e.HasIndex(x => x.NormalizedUsername).IsUnique();
            e.HasIndex(x => x.NormalizedEmail).IsUnique();
        });

        modelBuilder.Entity<RefreshToken>(e =>
        {
            e.ToTable("refresh_tokens");
            e.HasKey(x => x.Id);
            e.Property(x => x.TokenHash).HasMaxLength(128).IsRequired();
            e.HasIndex(x => x.TokenHash).IsUnique();
            e.HasOne(x => x.Account).WithMany(a => a.RefreshTokens).HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<UniversityVerificationRequest>(e =>
        {
            e.ToTable("university_verification_requests");
            e.HasKey(x => x.Id);
            e.HasOne(x => x.Account).WithMany(a => a.VerificationRequests).HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Cascade);
        });

        // Profiles & Checkpoints
        modelBuilder.Entity<PlayerProfile>(e =>
        {
            e.ToTable("player_profiles");
            e.HasKey(x => x.Id);
            e.Property(x => x.DisplayName).HasMaxLength(64).IsRequired();
            e.Property(x => x.HomeZoneId).HasMaxLength(64).IsRequired();
            e.HasIndex(x => x.AccountId).IsUnique();
            e.HasOne(x => x.Account).WithOne(a => a.Profile).HasForeignKey<PlayerProfile>(x => x.AccountId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PlayerStateCheckpoint>(e =>
        {
            e.ToTable("player_state_checkpoints");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.PlayerId).IsUnique();
            e.HasOne(x => x.Player).WithOne(p => p.StateCheckpoint).HasForeignKey<PlayerStateCheckpoint>(x => x.PlayerId).OnDelete(DeleteBehavior.Cascade);
        });

        // Module 3: PostgreSQL Avatar Customization, Clothing Items, Player Inventory, Equipped Items
        modelBuilder.Entity<AvatarCustomization>(e =>
        {
            e.ToTable("avatar_customizations");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.PlayerId).IsUnique();
            e.HasOne(x => x.Player).WithOne(p => p.AvatarCustomization).HasForeignKey<AvatarCustomization>(x => x.PlayerId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ClothingItem>(e =>
        {
            e.ToTable("clothing_items");
            e.HasKey(x => x.Id);
            e.Property(x => x.Code).HasMaxLength(64).IsRequired();
            e.HasIndex(x => x.Code).IsUnique();
        });

        modelBuilder.Entity<PlayerInventoryItem>(e =>
        {
            e.ToTable("player_inventory");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.PlayerId, x.ItemKind });
            e.HasOne(x => x.Player).WithMany(p => p.InventoryItems).HasForeignKey(x => x.PlayerId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.ClothingItem).WithMany().HasForeignKey(x => x.ClothingItemId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.WorldItem).WithMany().HasForeignKey(x => x.WorldItemId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<EquippedItem>(e =>
        {
            e.ToTable("equipped_items");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.PlayerId, x.Slot }).IsUnique();
            e.HasIndex(x => x.PlayerInventoryItemId).IsUnique();
            e.HasOne(x => x.Player).WithMany(p => p.EquippedItems).HasForeignKey(x => x.PlayerId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.InventoryItem).WithOne(i => i.EquippedItem).HasForeignKey<EquippedItem>(x => x.PlayerInventoryItemId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.ClothingItem).WithMany().HasForeignKey(x => x.ClothingItemId).OnDelete(DeleteBehavior.Restrict);
        });

        // Sessions & Servers
        modelBuilder.Entity<DedicatedServerNode>(e =>
        {
            e.ToTable("dedicated_server_nodes");
            e.HasKey(x => x.Id);
            e.Property(x => x.ServerKey).HasMaxLength(64).IsRequired();
            e.HasIndex(x => x.ServerKey).IsUnique();
        });

        modelBuilder.Entity<MultiplayerSession>(e =>
        {
            e.ToTable("multiplayer_sessions");
            e.HasKey(x => x.Id);
            e.Property(x => x.SessionCode).HasMaxLength(32).IsRequired();
            e.HasIndex(x => x.SessionCode).IsUnique();
            e.HasOne(x => x.ServerNode).WithMany().HasForeignKey(x => x.ServerNodeId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<SessionParticipant>(e =>
        {
            e.ToTable("session_participants");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.JoinTicketId).IsUnique();
            e.HasOne(x => x.Session).WithMany(s => s.Participants).HasForeignKey(x => x.SessionId).OnDelete(DeleteBehavior.Cascade);
        });

        // Social
        modelBuilder.Entity<Friendship>(e =>
        {
            e.ToTable("friendships");
            e.HasKey(x => x.Id);
            e.Property(x => x.NormalizedPairKey).HasMaxLength(100).IsRequired();
            e.HasIndex(x => x.NormalizedPairKey).IsUnique();
        });

        modelBuilder.Entity<PlayerBlock>(e =>
        {
            e.ToTable("player_blocks");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.BlockerId, x.BlockedId }).IsUnique();
        });

        modelBuilder.Entity<PlayerFollow>(e =>
        {
            e.ToTable("player_follows");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.FollowerId, x.FolloweeId }).IsUnique();
        });

        // Community & Messaging
        modelBuilder.Entity<CommunityGroup>(e =>
        {
            e.ToTable("communities");
            e.HasKey(x => x.Id);
            e.Property(x => x.Slug).HasMaxLength(80).IsRequired();
            e.HasIndex(x => x.Slug).IsUnique();
        });

        modelBuilder.Entity<CommunityMember>(e =>
        {
            e.ToTable("community_members");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.CommunityId, x.PlayerId }).IsUnique();
            e.HasOne(x => x.Community).WithMany(c => c.Members).HasForeignKey(x => x.CommunityId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ChatChannel>(e =>
        {
            e.ToTable("chat_channels");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.DirectPairKey).IsUnique().HasFilter("\"DirectPairKey\" IS NOT NULL");
            e.HasOne(x => x.Community).WithMany(c => c.Channels).HasForeignKey(x => x.CommunityId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ChatMessage>(e =>
        {
            e.ToTable("chat_messages");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.ChannelId, x.CreatedAt });
            e.HasOne(x => x.Channel).WithMany(c => c.Messages).HasForeignKey(x => x.ChannelId).OnDelete(DeleteBehavior.Cascade);
        });

        // World & NPCs
        modelBuilder.Entity<WorldZone>(e =>
        {
            e.ToTable("world_zones");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasMaxLength(64);
        });

        modelBuilder.Entity<WorldLandmark>(e =>
        {
            e.ToTable("world_landmarks");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Code).IsUnique();
            e.HasOne(x => x.Zone).WithMany(z => z.Landmarks).HasForeignKey(x => x.ZoneId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<NpcDefinition>(e =>
        {
            e.ToTable("npc_definitions");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Code).IsUnique();
            e.HasOne(x => x.Zone).WithMany(z => z.Npcs).HasForeignKey(x => x.ZoneId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<QuestDefinition>(e =>
        {
            e.ToTable("quest_definitions");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Code).IsUnique();
        });

        modelBuilder.Entity<PlayerQuest>(e =>
        {
            e.ToTable("player_quests");
            e.HasKey(x => x.Id);
            e.HasOne(x => x.Quest).WithMany().HasForeignKey(x => x.QuestId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<WorldInteractionLog>(e =>
        {
            e.ToTable("world_interaction_logs");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.PlayerId, x.OccurredAt });
        });

        // Economy
        modelBuilder.Entity<WorldItem>(e =>
        {
            e.ToTable("world_items");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Code).IsUnique();
        });

        modelBuilder.Entity<ShopListing>(e =>
        {
            e.ToTable("shop_listings");
            e.HasKey(x => x.Id);
            e.HasOne(x => x.ClothingItem).WithMany().HasForeignKey(x => x.ClothingItemId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.WorldItem).WithMany().HasForeignKey(x => x.WorldItemId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PlayerWallet>(e =>
        {
            e.ToTable("player_wallets");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.PlayerId).IsUnique();
            e.Property(x => x.Version).IsConcurrencyToken();
            e.HasOne(x => x.Player).WithOne(p => p.Wallet).HasForeignKey<PlayerWallet>(x => x.PlayerId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<WalletTransaction>(e =>
        {
            e.ToTable("wallet_transactions");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.PlayerId, x.CreatedAt });
            e.HasIndex(x => new { x.PlayerId, x.IdempotencyKey }).IsUnique().HasFilter("\"IdempotencyKey\" IS NOT NULL");
            e.HasOne(x => x.Wallet).WithMany(w => w.Transactions).HasForeignKey(x => x.WalletId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PlayerTrade>(e =>
        {
            e.ToTable("player_trades");
            e.HasKey(x => x.Id);
        });

        modelBuilder.Entity<TradeItem>(e =>
        {
            e.ToTable("trade_items");
            e.HasKey(x => x.Id);
            e.HasOne(x => x.Trade).WithMany(t => t.Items).HasForeignKey(x => x.TradeId).OnDelete(DeleteBehavior.Cascade);
        });

        // Notifications
        modelBuilder.Entity<Notification>(e =>
        {
            e.ToTable("notifications");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.RecipientPlayerId, x.IsRead, x.CreatedAt });
        });

        modelBuilder.Entity<NotificationPreference>(e =>
        {
            e.ToTable("notification_preferences");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.PlayerId).IsUnique();
        });

        // Moderation & Security
        modelBuilder.Entity<PlayerReport>(e =>
        {
            e.ToTable("player_reports");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.Status, x.CreatedAt });
        });

        modelBuilder.Entity<ModerationAction>(e =>
        {
            e.ToTable("moderation_actions");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.TargetAccountId, x.IsActive });
        });

        modelBuilder.Entity<SecurityAuditLog>(e =>
        {
            e.ToTable("security_audit_logs");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.EventType, x.CreatedAt });
        });

        modelBuilder.Entity<BannedTerm>(e =>
        {
            e.ToTable("banned_terms");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Term).IsUnique();
        });

        // Analytics
        modelBuilder.Entity<AnalyticsEvent>(e =>
        {
            e.ToTable("analytics_events");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.EventName, x.OccurredAt });
            e.HasIndex(x => new { x.ZoneId, x.OccurredAt });
        });

        // SQLite test compatibility for DateTimeOffset ORDER BY / range filters
        if (!Database.IsNpgsql())
        {
            var dtoConverter = new DateTimeOffsetToBinaryConverter();
            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                foreach (var prop in entityType.GetProperties())
                {
                    if (prop.ClrType == typeof(DateTimeOffset) || prop.ClrType == typeof(DateTimeOffset?))
                        prop.SetValueConverter(dtoConverter);
                }
            }
        }
    }

    private sealed class NoOpAsyncDisposable : IAsyncDisposable
    {
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
