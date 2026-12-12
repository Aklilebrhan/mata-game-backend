using System.Data;
using Mata.Application.Abstractions.Caching;
using Mata.Application.Abstractions.Persistence;
using Mata.Application.Abstractions.Realtime;
using Mata.Application.Common;
using Mata.Application.Notifications;
using Mata.Contracts.Avatars;
using Mata.Contracts.Common;
using Mata.Contracts.Economy;
using Mata.Contracts.Notifications;
using Mata.Domain.Entities.Avatars;
using Mata.Domain.Entities.Economy;
using Mata.Shared;
using Microsoft.EntityFrameworkCore;

namespace Mata.Application.Economy;

public interface IEconomyService
{
    Task<Result<WalletDto>> GetWalletAsync(Guid playerId, CancellationToken ct = default);
    Task<PagedResult<WalletTransactionDto>> GetLedgerAsync(Guid playerId, int page, int pageSize, CancellationToken ct = default);
    Task<IReadOnlyList<ShopListingDto>> GetShopListingsAsync(string? zoneId, Guid? npcId, CancellationToken ct = default);
    Task<Result<WalletDto>> PurchaseListingAsync(Guid playerId, PurchaseItemRequest request, CancellationToken ct = default);
    Task<Result<WalletDto>> UseWorldItemAsync(Guid playerId, UseInventoryItemRequest request, CancellationToken ct = default);
    Task<Result<WalletDto>> TransferCreditsAsync(Guid senderPlayerId, TransferCreditsRequest request, CancellationToken ct = default);
    Task<Result<TradeDto>> CreateTradeAsync(Guid initiatorPlayerId, CreateTradeRequest request, CancellationToken ct = default);
    Task<Result<TradeDto>> RespondTradeAsync(Guid playerId, Guid tradeId, bool accept, CancellationToken ct = default);
}

public sealed class EconomyService(
    IMataDbContext db,
    IRealTimeStateStore stateStore,
    INotificationService notifications,
    IMataMetrics metrics,
    IClock clock) : IEconomyService
{
    public async Task<Result<WalletDto>> GetWalletAsync(Guid playerId, CancellationToken ct = default)
    {
        var wallet = await db.PlayerWallets.AsNoTracking().FirstOrDefaultAsync(w => w.PlayerId == playerId, ct);
        if (wallet is null)
            return AppError.NotFound("economy.wallet_not_found", "Wallet not found.");

        return ToWalletDto(wallet);
    }

    public async Task<PagedResult<WalletTransactionDto>> GetLedgerAsync(
        Guid playerId,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.WalletTransactions.AsNoTracking().Where(t => t.PlayerId == playerId);
        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(t => t.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new WalletTransactionDto
            {
                Id = t.Id,
                CurrencyType = t.CurrencyType,
                Amount = t.Amount,
                BalanceAfter = t.BalanceAfter,
                TransactionType = t.TransactionType,
                Description = t.Description,
                ReferenceId = t.ReferenceId,
                CreatedAt = t.CreatedAt
            })
            .ToListAsync(ct);

        return new PagedResult<WalletTransactionDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }

    public async Task<IReadOnlyList<ShopListingDto>> GetShopListingsAsync(
        string? zoneId,
        Guid? npcId,
        CancellationToken ct = default)
    {
        var query = db.ShopListings
            .AsNoTracking()
            .Include(l => l.ClothingItem)
            .Include(l => l.WorldItem)
            .Where(l => l.IsActive);

        if (!string.IsNullOrWhiteSpace(zoneId))
            query = query.Where(l => l.ZoneId == zoneId);

        if (npcId.HasValue)
            query = query.Where(l => l.NpcId == npcId.Value);

        var listings = await query.OrderBy(l => l.ZoneId).ThenBy(l => l.PriceCredits).ToListAsync(ct);
        return listings.Select(l => new ShopListingDto
        {
            ListingId = l.Id,
            ZoneId = l.ZoneId,
            NpcId = l.NpcId,
            ItemKind = l.ItemKind,
            ClothingItemId = l.ClothingItemId,
            WorldItemId = l.WorldItemId,
            Code = l.ItemKind == InventoryItemKind.Clothing ? (l.ClothingItem?.Code ?? "") : (l.WorldItem?.Code ?? ""),
            Name = l.ItemKind == InventoryItemKind.Clothing ? (l.ClothingItem?.Name ?? "") : (l.WorldItem?.Name ?? ""),
            Description = l.ItemKind == InventoryItemKind.Clothing ? (l.ClothingItem?.Description ?? "") : (l.WorldItem?.Description ?? ""),
            PriceCredits = l.PriceCredits,
            RemainingStock = l.RemainingStock
        }).ToList();
    }

    public async Task<Result<WalletDto>> PurchaseListingAsync(
        Guid playerId,
        PurchaseItemRequest request,
        CancellationToken ct = default)
    {
        if (request.Quantity is <= 0 or > 99)
            return AppError.Validation("economy.invalid_quantity", "Quantity must be between 1 and 99.");

        await using var txScope = await db.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        try
        {
            var listing = await db.ShopListings
                .Include(l => l.ClothingItem)
                .Include(l => l.WorldItem)
                .FirstOrDefaultAsync(l => l.Id == request.ListingId && l.IsActive, ct);

            if (listing is null)
                return AppError.NotFound("economy.listing_not_found", "Shop listing not found.");

            if (listing.RemainingStock.HasValue && listing.RemainingStock.Value < request.Quantity)
                return AppError.Conflict("economy.out_of_stock", "Not enough stock available.");

            var totalCost = listing.PriceCredits * request.Quantity;
            var now = clock.UtcNow;
            var itemName = listing.ItemKind == InventoryItemKind.Clothing
                ? listing.ClothingItem?.Name ?? "Clothing Item"
                : listing.WorldItem?.Name ?? "World Item";

            var debit = await WalletLedgerHelper.ApplyCreditDeltaAsync(
                db,
                playerId,
                CurrencyType.Credits,
                -totalCost,
                TransactionType.ShopPurchase,
                $"Purchased {request.Quantity}x {itemName} at {listing.ZoneId}",
                now,
                referenceId: listing.Id.ToString(),
                idempotencyKey: request.IdempotencyKey,
                ct: ct);

            if (debit.IsFailure)
            {
                await db.RollbackTransactionAsync(ct);
                return debit.Error!;
            }

            if (listing.RemainingStock.HasValue)
                listing.RemainingStock -= request.Quantity;

            // Grant inventory item (stack WorldItem; stack or add ClothingItem)
            if (listing.ItemKind == InventoryItemKind.WorldItem && listing.WorldItemId.HasValue)
            {
                var existing = await db.PlayerInventoryItems.FirstOrDefaultAsync(i =>
                    i.PlayerId == playerId && i.ItemKind == InventoryItemKind.WorldItem && i.WorldItemId == listing.WorldItemId.Value, ct);

                if (existing is not null)
                    existing.Quantity += request.Quantity;
                else
                    db.PlayerInventoryItems.Add(new PlayerInventoryItem
                    {
                        PlayerId = playerId,
                        ItemKind = InventoryItemKind.WorldItem,
                        WorldItemId = listing.WorldItemId.Value,
                        Quantity = request.Quantity,
                        AcquiredSource = $"Shop:{listing.ZoneId}",
                        AcquiredAt = now
                    });
            }
            else if (listing.ClothingItemId.HasValue)
            {
                var existing = await db.PlayerInventoryItems.FirstOrDefaultAsync(i =>
                    i.PlayerId == playerId && i.ItemKind == InventoryItemKind.Clothing && i.ClothingItemId == listing.ClothingItemId.Value, ct);

                if (existing is not null)
                {
                    existing.Quantity += request.Quantity;
                    if (!string.IsNullOrWhiteSpace(request.CustomColorHex))
                        existing.CustomColorHex = request.CustomColorHex;
                }
                else
                {
                    db.PlayerInventoryItems.Add(new PlayerInventoryItem
                    {
                        PlayerId = playerId,
                        ItemKind = InventoryItemKind.Clothing,
                        ClothingItemId = listing.ClothingItemId.Value,
                        Quantity = request.Quantity,
                        CustomColorHex = request.CustomColorHex ?? listing.ClothingItem?.DefaultColorHex,
                        AcquiredSource = $"Shop:{listing.ZoneId}",
                        AcquiredAt = now
                    });
                }
            }

            await db.SaveChangesAsync(ct);
            await db.CommitTransactionAsync(ct);
            metrics.RecordEconomyVolume(totalCost, TransactionType.ShopPurchase.ToString());

            return await GetWalletAsync(playerId, ct);
        }
        catch
        {
            await db.RollbackTransactionAsync(ct);
            throw;
        }
    }

    public async Task<Result<WalletDto>> UseWorldItemAsync(
        Guid playerId,
        UseInventoryItemRequest request,
        CancellationToken ct = default)
    {
        if (request.Quantity <= 0)
            return AppError.Validation("economy.invalid_quantity", "Quantity must be positive.");

        var inv = await db.PlayerInventoryItems
            .Include(i => i.WorldItem)
            .FirstOrDefaultAsync(i => i.Id == request.PlayerInventoryItemId && i.PlayerId == playerId, ct);

        if (inv is null || inv.Quantity < request.Quantity)
            return AppError.NotFound("economy.item_not_found", "Inventory item not found or insufficient quantity.");

        if (inv.ItemKind != InventoryItemKind.WorldItem || inv.WorldItem is null || !inv.WorldItem.IsConsumable)
            return AppError.Validation("economy.not_consumable", "This item cannot be consumed.");

        inv.Quantity -= request.Quantity;
        if (inv.Quantity == 0)
            db.PlayerInventoryItems.Remove(inv);

        var now = clock.UtcNow;
        var state = await stateStore.GetPlayerStateAsync(playerId, ct);
        if (state is not null)
        {
            state.Energy = Math.Clamp(state.Energy + (inv.WorldItem.EnergyRestore * request.Quantity), 0f, 100f);
            state.Hunger = Math.Clamp(state.Hunger + (inv.WorldItem.HungerRestore * request.Quantity), 0f, 100f);
            state.Mood = Math.Clamp(state.Mood + (inv.WorldItem.MoodBoost * request.Quantity), 0f, 100f);
            state.UpdatedAt = now;
            await stateStore.SetPlayerStateAsync(state, TimeSpan.FromMinutes(3), ct);
        }

        await db.SaveChangesAsync(ct);
        return await GetWalletAsync(playerId, ct);
    }

    public async Task<Result<WalletDto>> TransferCreditsAsync(
        Guid senderPlayerId,
        TransferCreditsRequest request,
        CancellationToken ct = default)
    {
        if (senderPlayerId == request.RecipientPlayerId)
            return AppError.Validation("economy.self_transfer", "Cannot transfer credits to yourself.");

        if (request.Amount <= 0 || request.Amount > 500_000)
            return AppError.Validation("economy.invalid_amount", "Transfer amount must be between 1 and 500,000.");

        var recipientExists = await db.PlayerProfiles.AsNoTracking().AnyAsync(p => p.Id == request.RecipientPlayerId, ct);
        if (!recipientExists)
            return AppError.NotFound("economy.recipient_not_found", "Recipient player not found.");

        await using var txScope = await db.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        try
        {
            var now = clock.UtcNow;
            var debit = await WalletLedgerHelper.ApplyCreditDeltaAsync(
                db, senderPlayerId, CurrencyType.Credits, -request.Amount,
                TransactionType.PlayerTransfer, $"Transfer to {request.RecipientPlayerId}: {request.Note}", now,
                referenceId: request.RecipientPlayerId.ToString(),
                idempotencyKey: request.IdempotencyKey,
                ct: ct);

            if (debit.IsFailure)
            {
                await db.RollbackTransactionAsync(ct);
                return debit.Error!;
            }

            var credit = await WalletLedgerHelper.ApplyCreditDeltaAsync(
                db, request.RecipientPlayerId, CurrencyType.Credits, request.Amount,
                TransactionType.PlayerTransfer, $"Transfer from {senderPlayerId}: {request.Note}", now,
                referenceId: senderPlayerId.ToString(),
                idempotencyKey: string.IsNullOrWhiteSpace(request.IdempotencyKey) ? null : $"{request.IdempotencyKey}:recv",
                ct: ct);

            if (credit.IsFailure)
            {
                await db.RollbackTransactionAsync(ct);
                return credit.Error!;
            }

            await db.SaveChangesAsync(ct);
            await db.CommitTransactionAsync(ct);
            metrics.RecordEconomyVolume(request.Amount, TransactionType.PlayerTransfer.ToString());

            await notifications.DispatchAsync(
                request.RecipientPlayerId,
                NotificationType.TradeOffer,
                "Credits Received",
                $"You received {request.Amount} Campus Credits.",
                ct: ct);

            return await GetWalletAsync(senderPlayerId, ct);
        }
        catch
        {
            await db.RollbackTransactionAsync(ct);
            throw;
        }
    }

    public async Task<Result<TradeDto>> CreateTradeAsync(
        Guid initiatorPlayerId,
        CreateTradeRequest request,
        CancellationToken ct = default)
    {
        if (initiatorPlayerId == request.TargetPlayerId)
            return AppError.Validation("economy.self_trade", "Cannot trade with yourself.");

        if (request.OfferedCredits < 0 || request.RequestedCredits < 0)
            return AppError.Validation("economy.negative_trade_credits", "Trade credits cannot be negative.");

        var targetExists = await db.PlayerProfiles.AsNoTracking().AnyAsync(p => p.Id == request.TargetPlayerId, ct);
        if (!targetExists)
            return AppError.NotFound("economy.target_not_found", "Target player not found.");

        var now = clock.UtcNow;
        var trade = new PlayerTrade
        {
            InitiatorPlayerId = initiatorPlayerId,
            TargetPlayerId = request.TargetPlayerId,
            OfferedCredits = request.OfferedCredits,
            RequestedCredits = request.RequestedCredits,
            Status = TradeStatus.Pending,
            CreatedAt = now
        };

        foreach (var offered in request.OfferedItems)
        {
            trade.Items.Add(new TradeItem
            {
                OwnerPlayerId = initiatorPlayerId,
                PlayerInventoryItemId = offered.PlayerInventoryItemId,
                Quantity = Math.Max(1, offered.Quantity)
            });
        }

        foreach (var reqItem in request.RequestedItems)
        {
            trade.Items.Add(new TradeItem
            {
                OwnerPlayerId = request.TargetPlayerId,
                PlayerInventoryItemId = reqItem.PlayerInventoryItemId,
                Quantity = Math.Max(1, reqItem.Quantity)
            });
        }

        db.PlayerTrades.Add(trade);
        await db.SaveChangesAsync(ct);

        await notifications.DispatchAsync(
            request.TargetPlayerId,
            NotificationType.TradeOffer,
            "New Trade Offer",
            "A student sent you an item/credit trade proposal.",
            $"{{\"tradeId\":\"{trade.Id}\"}}",
            ct);

        return ToTradeDto(trade);
    }

    public async Task<Result<TradeDto>> RespondTradeAsync(
        Guid playerId,
        Guid tradeId,
        bool accept,
        CancellationToken ct = default)
    {
        var trade = await db.PlayerTrades
            .Include(t => t.Items)
            .FirstOrDefaultAsync(t => t.Id == tradeId, ct);

        if (trade is null)
            return AppError.NotFound("economy.trade_not_found", "Trade offer not found.");

        if (trade.TargetPlayerId != playerId)
            return AppError.Forbidden("economy.not_trade_recipient", "Only the trade recipient can respond.");

        if (trade.Status != TradeStatus.Pending)
            return AppError.Conflict("economy.trade_not_pending", "Trade has already been finalized.");

        var now = clock.UtcNow;
        if (!accept)
        {
            trade.Status = TradeStatus.Declined;
            trade.CompletedAt = now;
            await db.SaveChangesAsync(ct);
            return ToTradeDto(trade);
        }

        await using var txScope = await db.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        try
        {
            if (trade.OfferedCredits > 0)
            {
                var d = await WalletLedgerHelper.ApplyCreditDeltaAsync(db, trade.InitiatorPlayerId, CurrencyType.Credits, -trade.OfferedCredits, TransactionType.Trade, $"Trade {trade.Id}", now, ct: ct);
                if (d.IsFailure) { await db.RollbackTransactionAsync(ct); return d.Error!; }
                var c = await WalletLedgerHelper.ApplyCreditDeltaAsync(db, trade.TargetPlayerId, CurrencyType.Credits, trade.OfferedCredits, TransactionType.Trade, $"Trade {trade.Id}", now, ct: ct);
                if (c.IsFailure) { await db.RollbackTransactionAsync(ct); return c.Error!; }
            }

            if (trade.RequestedCredits > 0)
            {
                var d = await WalletLedgerHelper.ApplyCreditDeltaAsync(db, trade.TargetPlayerId, CurrencyType.Credits, -trade.RequestedCredits, TransactionType.Trade, $"Trade {trade.Id}", now, ct: ct);
                if (d.IsFailure) { await db.RollbackTransactionAsync(ct); return d.Error!; }
                var c = await WalletLedgerHelper.ApplyCreditDeltaAsync(db, trade.InitiatorPlayerId, CurrencyType.Credits, trade.RequestedCredits, TransactionType.Trade, $"Trade {trade.Id}", now, ct: ct);
                if (c.IsFailure) { await db.RollbackTransactionAsync(ct); return c.Error!; }
            }

            foreach (var ti in trade.Items)
            {
                var inv = await db.PlayerInventoryItems
                    .Include(i => i.ClothingItem)
                    .Include(i => i.WorldItem)
                    .FirstOrDefaultAsync(i => i.Id == ti.PlayerInventoryItemId && i.PlayerId == ti.OwnerPlayerId, ct);

                if (inv is null || inv.Quantity < ti.Quantity || inv.IsLocked)
                {
                    await db.RollbackTransactionAsync(ct);
                    return AppError.Conflict("economy.trade_item_unavailable", "One or more traded items are no longer available.");
                }

                var isTradable = inv.ItemKind == InventoryItemKind.Clothing
                    ? (inv.ClothingItem?.IsTradable ?? false)
                    : (inv.WorldItem?.IsTradable ?? false);
                if (!isTradable)
                {
                    await db.RollbackTransactionAsync(ct);
                    return AppError.Validation("economy.item_not_tradable", "Trade includes a non-tradable item.");
                }

                var newOwnerId = ti.OwnerPlayerId == trade.InitiatorPlayerId ? trade.TargetPlayerId : trade.InitiatorPlayerId;

                // Unequip if currently equipped by original owner
                var equipped = await db.EquippedItems.FirstOrDefaultAsync(e => e.PlayerInventoryItemId == inv.Id, ct);
                if (equipped is not null && inv.Quantity == ti.Quantity)
                    db.EquippedItems.Remove(equipped);

                inv.Quantity -= ti.Quantity;
                if (inv.Quantity == 0)
                    db.PlayerInventoryItems.Remove(inv);

                db.PlayerInventoryItems.Add(new PlayerInventoryItem
                {
                    PlayerId = newOwnerId,
                    ItemKind = inv.ItemKind,
                    ClothingItemId = inv.ClothingItemId,
                    WorldItemId = inv.WorldItemId,
                    Quantity = ti.Quantity,
                    CustomColorHex = inv.CustomColorHex,
                    AcquiredSource = $"Trade:{trade.Id}",
                    AcquiredAt = now
                });
            }

            trade.Status = TradeStatus.Completed;
            trade.CompletedAt = now;
            await db.SaveChangesAsync(ct);
            await db.CommitTransactionAsync(ct);

            return ToTradeDto(trade);
        }
        catch
        {
            await db.RollbackTransactionAsync(ct);
            throw;
        }
    }

    private static WalletDto ToWalletDto(PlayerWallet w) => new()
    {
        PlayerId = w.PlayerId,
        CreditsBalance = w.CreditsBalance,
        TokensBalance = w.TokensBalance,
        DailyEarnedCredits = w.DailyEarnedCredits,
        UpdatedAt = w.UpdatedAt
    };

    private static TradeDto ToTradeDto(PlayerTrade t) => new()
    {
        TradeId = t.Id,
        InitiatorPlayerId = t.InitiatorPlayerId,
        TargetPlayerId = t.TargetPlayerId,
        OfferedCredits = t.OfferedCredits,
        RequestedCredits = t.RequestedCredits,
        Status = t.Status,
        CreatedAt = t.CreatedAt,
        CompletedAt = t.CompletedAt
    };
}
