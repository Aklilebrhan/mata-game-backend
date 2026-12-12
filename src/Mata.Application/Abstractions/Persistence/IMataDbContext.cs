using System.Data;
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

namespace Mata.Application.Abstractions.Persistence;

public interface IMataDbContext
{
    // Module 1: Accounts
    DbSet<Account> Accounts { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<UniversityVerificationRequest> UniversityVerificationRequests { get; }

    // Module 2: Profiles & Checkpoints
    DbSet<PlayerProfile> PlayerProfiles { get; }
    DbSet<PlayerStateCheckpoint> PlayerStateCheckpoints { get; }

    // Module 3: Avatars, Clothing, Inventory, Equipped
    DbSet<AvatarCustomization> AvatarCustomizations { get; }
    DbSet<ClothingItem> ClothingItems { get; }
    DbSet<PlayerInventoryItem> PlayerInventoryItems { get; }
    DbSet<EquippedItem> EquippedItems { get; }

    // Module 4: Multiplayer Sessions & Dedicated Servers
    DbSet<DedicatedServerNode> DedicatedServerNodes { get; }
    DbSet<MultiplayerSession> MultiplayerSessions { get; }
    DbSet<SessionParticipant> SessionParticipants { get; }

    // Module 6: Social & Friendships
    DbSet<Friendship> Friendships { get; }
    DbSet<PlayerBlock> PlayerBlocks { get; }
    DbSet<PlayerFollow> PlayerFollows { get; }

    // Module 7: Community & Messaging
    DbSet<CommunityGroup> Communities { get; }
    DbSet<CommunityMember> CommunityMembers { get; }
    DbSet<ChatChannel> ChatChannels { get; }
    DbSet<ChatMessage> ChatMessages { get; }

    // Module 8: NPC & World Interaction
    DbSet<WorldZone> WorldZones { get; }
    DbSet<WorldLandmark> WorldLandmarks { get; }
    DbSet<NpcDefinition> NpcDefinitions { get; }
    DbSet<QuestDefinition> QuestDefinitions { get; }
    DbSet<PlayerQuest> PlayerQuests { get; }
    DbSet<WorldInteractionLog> WorldInteractionLogs { get; }

    // Module 9: Economy & Inventory
    DbSet<WorldItem> WorldItems { get; }
    DbSet<ShopListing> ShopListings { get; }
    DbSet<PlayerWallet> PlayerWallets { get; }
    DbSet<WalletTransaction> WalletTransactions { get; }
    DbSet<PlayerTrade> PlayerTrades { get; }
    DbSet<TradeItem> TradeItems { get; }

    // Module 10: Notifications
    DbSet<Notification> Notifications { get; }
    DbSet<NotificationPreference> NotificationPreferences { get; }

    // Module 11: Moderation & Security
    DbSet<PlayerReport> PlayerReports { get; }
    DbSet<ModerationAction> ModerationActions { get; }
    DbSet<SecurityAuditLog> SecurityAuditLogs { get; }
    DbSet<BannedTerm> BannedTerms { get; }

    // Module 12: Analytics
    DbSet<AnalyticsEvent> AnalyticsEvents { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task<IAsyncDisposable> BeginTransactionAsync(IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, CancellationToken cancellationToken = default);
    Task CommitTransactionAsync(CancellationToken cancellationToken = default);
    Task RollbackTransactionAsync(CancellationToken cancellationToken = default);
}
