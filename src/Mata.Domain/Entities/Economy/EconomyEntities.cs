using Mata.Contracts.Avatars;
using Mata.Contracts.Economy;
using Mata.Domain.Entities.Avatars;
using Mata.Domain.Entities.Profiles;

namespace Mata.Domain.Entities.Economy;

public sealed class WorldItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = "Consumable";
    public long PriceCredits { get; set; }
    public bool IsConsumable { get; set; } = true;
    public bool IsTradable { get; set; } = true;
    public float EnergyRestore { get; set; }
    public float HungerRestore { get; set; }
    public float MoodBoost { get; set; }
}

public sealed class ShopListing
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string ZoneId { get; set; } = string.Empty;
    public Guid? NpcId { get; set; }
    public InventoryItemKind ItemKind { get; set; }
    public Guid? ClothingItemId { get; set; }
    public Guid? WorldItemId { get; set; }
    public long PriceCredits { get; set; }
    public int? RemainingStock { get; set; }
    public bool IsActive { get; set; } = true;

    public ClothingItem? ClothingItem { get; set; }
    public WorldItem? WorldItem { get; set; }
}

public sealed class PlayerWallet
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PlayerId { get; set; }
    public long CreditsBalance { get; set; }
    public long TokensBalance { get; set; }
    public long DailyEarnedCredits { get; set; }
    public DateTimeOffset DailyResetAt { get; set; }
    public int Version { get; set; } = 1;
    public DateTimeOffset UpdatedAt { get; set; }

    public PlayerProfile Player { get; set; } = null!;
    public List<WalletTransaction> Transactions { get; set; } = [];
}

public sealed class WalletTransaction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid WalletId { get; set; }
    public Guid PlayerId { get; set; }
    public CurrencyType CurrencyType { get; set; }
    public long Amount { get; set; }
    public long BalanceAfter { get; set; }
    public TransactionType TransactionType { get; set; }
    public string? ReferenceId { get; set; }
    public string? IdempotencyKey { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }

    public PlayerWallet Wallet { get; set; } = null!;
}

public sealed class PlayerTrade
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid InitiatorPlayerId { get; set; }
    public Guid TargetPlayerId { get; set; }
    public long OfferedCredits { get; set; }
    public long RequestedCredits { get; set; }
    public TradeStatus Status { get; set; } = TradeStatus.Pending;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }

    public List<TradeItem> Items { get; set; } = [];
}

public sealed class TradeItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TradeId { get; set; }
    public Guid OwnerPlayerId { get; set; }
    public Guid PlayerInventoryItemId { get; set; }
    public int Quantity { get; set; } = 1;

    public PlayerTrade Trade { get; set; } = null!;
}
