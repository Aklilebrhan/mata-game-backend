using System;
using System.Collections.Generic;
using Mata.Contracts.Avatars;

namespace Mata.Contracts.Economy
{
    public enum CurrencyType
    {
        Credits = 0,
        Tokens = 1
    }

    public enum TransactionType
    {
        StarterGrant = 0,
        QuestReward = 1,
        GigWage = 2,
        ShopPurchase = 3,
        ShopSale = 4,
        PlayerTransfer = 5,
        Trade = 6,
        TransitFare = 7,
        ItemConsumed = 8,
        AdminAdjustment = 9
    }

    public enum TradeStatus
    {
        Pending = 0,
        Completed = 1,
        Declined = 2,
        Cancelled = 3
    }

    public sealed class WalletDto
    {
        public Guid PlayerId { get; set; }
        public long CreditsBalance { get; set; }
        public long TokensBalance { get; set; }
        public long DailyEarnedCredits { get; set; }
        public DateTimeOffset UpdatedAt { get; set; }
    }

    public sealed class WalletTransactionDto
    {
        public Guid Id { get; set; }
        public CurrencyType CurrencyType { get; set; }
        public long Amount { get; set; }
        public long BalanceAfter { get; set; }
        public TransactionType TransactionType { get; set; }
        public string Description { get; set; } = string.Empty;
        public string? ReferenceId { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
    }

    public sealed class WorldItemDto
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public long PriceCredits { get; set; }
        public bool IsConsumable { get; set; }
        public bool IsTradable { get; set; }
        public float EnergyRestore { get; set; }
        public float HungerRestore { get; set; }
        public float MoodBoost { get; set; }
    }

    public sealed class ShopListingDto
    {
        public Guid ListingId { get; set; }
        public string ZoneId { get; set; } = string.Empty;
        public Guid? NpcId { get; set; }
        public InventoryItemKind ItemKind { get; set; }
        public Guid? ClothingItemId { get; set; }
        public Guid? WorldItemId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public long PriceCredits { get; set; }
        public int? RemainingStock { get; set; }
    }

    public sealed class PurchaseItemRequest
    {
        public Guid ListingId { get; set; }
        public int Quantity { get; set; } = 1;
        public string? CustomColorHex { get; set; }
        public string IdempotencyKey { get; set; } = string.Empty;
    }

    public sealed class UseInventoryItemRequest
    {
        public Guid PlayerInventoryItemId { get; set; }
        public int Quantity { get; set; } = 1;
    }

    public sealed class TransferCreditsRequest
    {
        public Guid RecipientPlayerId { get; set; }
        public long Amount { get; set; }
        public string Note { get; set; } = string.Empty;
        public string IdempotencyKey { get; set; } = string.Empty;
    }

    public sealed class CreateTradeRequest
    {
        public Guid TargetPlayerId { get; set; }
        public long OfferedCredits { get; set; }
        public long RequestedCredits { get; set; }
        public List<TradeItemEntry> OfferedItems { get; set; } = new List<TradeItemEntry>();
        public List<TradeItemEntry> RequestedItems { get; set; } = new List<TradeItemEntry>();
    }

    public sealed class TradeItemEntry
    {
        public Guid PlayerInventoryItemId { get; set; }
        public int Quantity { get; set; } = 1;
    }

    public sealed class TradeDto
    {
        public Guid TradeId { get; set; }
        public Guid InitiatorPlayerId { get; set; }
        public Guid TargetPlayerId { get; set; }
        public long OfferedCredits { get; set; }
        public long RequestedCredits { get; set; }
        public TradeStatus Status { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset? CompletedAt { get; set; }
    }
}
