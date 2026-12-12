using Mata.Application.Abstractions.Caching;
using Mata.Application.Abstractions.Persistence;
using Mata.Application.Abstractions.Realtime;
using Mata.Application.Common;
using Mata.Contracts.Avatars;
using Mata.Domain.Entities.Avatars;
using Mata.Shared;
using Microsoft.EntityFrameworkCore;

namespace Mata.Application.Avatars;

public interface IAvatarService
{
    Task<Result<PlayerAvatarLoadoutDto>> GetLoadoutAsync(Guid playerId, CancellationToken ct = default);
    Task<Result<AvatarCustomizationDto>> UpdateCustomizationAsync(Guid playerId, UpdateAvatarCustomizationRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<ClothingItemDto>> GetClothingCatalogAsync(ClothingCategory? category, EquipmentSlot? slot, ItemRarity? rarity, CancellationToken ct = default);
    Task<IReadOnlyList<PlayerInventoryItemDto>> GetInventoryAsync(Guid playerId, InventoryItemKind? kind, CancellationToken ct = default);
    Task<Result<PlayerAvatarLoadoutDto>> EquipClothingItemAsync(Guid playerId, EquipClothingRequest request, CancellationToken ct = default);
    Task<Result<PlayerAvatarLoadoutDto>> UnequipSlotAsync(Guid playerId, EquipmentSlot slot, CancellationToken ct = default);
}

public sealed class AvatarService(
    IMataDbContext db,
    IRealTimeStateStore stateStore,
    IRealtimeNotifier realtime,
    IClock clock) : IAvatarService
{
    public async Task<Result<PlayerAvatarLoadoutDto>> GetLoadoutAsync(Guid playerId, CancellationToken ct = default)
    {
        var avatar = await db.AvatarCustomizations.AsNoTracking().FirstOrDefaultAsync(a => a.PlayerId == playerId, ct);
        if (avatar is null)
            return AppError.NotFound("avatar.not_found", "Avatar customization not found.");

        var equipped = await db.EquippedItems
            .AsNoTracking()
            .Include(e => e.ClothingItem)
            .Where(e => e.PlayerId == playerId)
            .OrderBy(e => e.Slot)
            .ToListAsync(ct);

        return new PlayerAvatarLoadoutDto
        {
            Customization = DomainMappers.ToAvatarDto(avatar),
            EquippedItems = equipped.Select(DomainMappers.ToEquippedDto).ToList()
        };
    }

    public async Task<Result<AvatarCustomizationDto>> UpdateCustomizationAsync(
        Guid playerId,
        UpdateAvatarCustomizationRequest request,
        CancellationToken ct = default)
    {
        if (request.HeightScale is < 0.75f or > 1.25f)
            return AppError.Validation("avatar.invalid_height", "HeightScale must be between 0.75 and 1.25.");

        if (request.VoicePitch is < 0.70f or > 1.35f)
            return AppError.Validation("avatar.invalid_voice_pitch", "VoicePitch must be between 0.70 and 1.35.");

        var avatar = await db.AvatarCustomizations.FirstOrDefaultAsync(a => a.PlayerId == playerId, ct);
        if (avatar is null)
            return AppError.NotFound("avatar.not_found", "Avatar customization not found.");

        avatar.BodyType = request.BodyType;
        avatar.HeightScale = request.HeightScale;
        avatar.SkinToneHex = NormalizeHex(request.SkinToneHex, "#8D5524");
        avatar.FacePresetId = request.FacePresetId.Trim();
        avatar.EyeStyleId = request.EyeStyleId.Trim();
        avatar.EyeColorHex = NormalizeHex(request.EyeColorHex, "#2B1B17");
        avatar.EyebrowStyleId = request.EyebrowStyleId.Trim();
        avatar.HairStyleId = request.HairStyleId.Trim();
        avatar.HairColorHex = NormalizeHex(request.HairColorHex, "#1A1A1A");
        avatar.FacialHairStyleId = request.FacialHairStyleId.Trim();
        avatar.VoicePitch = request.VoicePitch;
        avatar.AnimationStyleId = request.AnimationStyleId.Trim();
        avatar.CustomSlidersJson = DomainMappers.SerializeSliders(request.CustomSliders);
        avatar.UpdatedAt = clock.UtcNow;

        await db.SaveChangesAsync(ct);
        await NotifyActiveSessionLoadoutChangedAsync(playerId, ct);

        return DomainMappers.ToAvatarDto(avatar);
    }

    public async Task<IReadOnlyList<ClothingItemDto>> GetClothingCatalogAsync(
        ClothingCategory? category,
        EquipmentSlot? slot,
        ItemRarity? rarity,
        CancellationToken ct = default)
    {
        var query = db.ClothingItems.AsNoTracking().AsQueryable();

        if (category.HasValue)
            query = query.Where(c => c.Category == category.Value);
        if (slot.HasValue)
            query = query.Where(c => c.Slot == slot.Value);
        if (rarity.HasValue)
            query = query.Where(c => c.Rarity == rarity.Value);

        var items = await query.OrderBy(c => c.Slot).ThenBy(c => c.PriceCredits).ToListAsync(ct);
        return items.Select(DomainMappers.ToClothingDto).ToList();
    }

    public async Task<IReadOnlyList<PlayerInventoryItemDto>> GetInventoryAsync(
        Guid playerId,
        InventoryItemKind? kind,
        CancellationToken ct = default)
    {
        var query = db.PlayerInventoryItems
            .AsNoTracking()
            .Include(i => i.ClothingItem)
            .Include(i => i.WorldItem)
            .Where(i => i.PlayerId == playerId && i.Quantity > 0);

        if (kind.HasValue)
            query = query.Where(i => i.ItemKind == kind.Value);

        var items = await query.OrderByDescending(i => i.AcquiredAt).ToListAsync(ct);
        var equippedIds = (await db.EquippedItems
                .AsNoTracking()
                .Where(e => e.PlayerId == playerId)
                .Select(e => e.PlayerInventoryItemId)
                .ToListAsync(ct))
            .ToHashSet();

        return items.Select(i => DomainMappers.ToInventoryDto(i, equippedIds)).ToList();
    }

    public async Task<Result<PlayerAvatarLoadoutDto>> EquipClothingItemAsync(
        Guid playerId,
        EquipClothingRequest request,
        CancellationToken ct = default)
    {
        var inv = await db.PlayerInventoryItems
            .Include(i => i.ClothingItem)
            .FirstOrDefaultAsync(i => i.Id == request.PlayerInventoryItemId && i.PlayerId == playerId, ct);

        if (inv is null || inv.Quantity <= 0)
            return AppError.NotFound("avatar.inventory_item_not_found", "Clothing inventory item not found.");

        if (inv.ItemKind != InventoryItemKind.Clothing || inv.ClothingItem is null)
            return AppError.Validation("avatar.not_clothing", "Only clothing items can be equipped to avatar slots.");

        var player = await db.PlayerProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.Id == playerId, ct);
        if (player is not null && player.Level < inv.ClothingItem.RequiredLevel)
            return AppError.Forbidden("avatar.level_too_low", $"Requires level {inv.ClothingItem.RequiredLevel} to equip this item.");

        var color = !string.IsNullOrWhiteSpace(request.ColorTintHex) && inv.ClothingItem.SupportsColorTint
            ? NormalizeHex(request.ColorTintHex, inv.ClothingItem.DefaultColorHex)
            : (inv.CustomColorHex ?? inv.ClothingItem.DefaultColorHex);

        var existingInSlot = await db.EquippedItems
            .FirstOrDefaultAsync(e => e.PlayerId == playerId && e.Slot == inv.ClothingItem.Slot, ct);

        var now = clock.UtcNow;
        if (existingInSlot is not null)
        {
            existingInSlot.PlayerInventoryItemId = inv.Id;
            existingInSlot.ClothingItemId = inv.ClothingItem.Id;
            existingInSlot.EquippedColorHex = color;
            existingInSlot.EquippedAt = now;
        }
        else
        {
            db.EquippedItems.Add(new EquippedItem
            {
                PlayerId = playerId,
                Slot = inv.ClothingItem.Slot,
                PlayerInventoryItemId = inv.Id,
                ClothingItemId = inv.ClothingItem.Id,
                EquippedColorHex = color,
                EquippedAt = now
            });
        }

        await db.SaveChangesAsync(ct);
        await NotifyActiveSessionLoadoutChangedAsync(playerId, ct);
        return await GetLoadoutAsync(playerId, ct);
    }

    public async Task<Result<PlayerAvatarLoadoutDto>> UnequipSlotAsync(
        Guid playerId,
        EquipmentSlot slot,
        CancellationToken ct = default)
    {
        var existing = await db.EquippedItems
            .FirstOrDefaultAsync(e => e.PlayerId == playerId && e.Slot == slot, ct);

        if (existing is null)
            return AppError.NotFound("avatar.slot_empty", $"Nothing is equipped in slot '{slot}'.");

        db.EquippedItems.Remove(existing);
        await db.SaveChangesAsync(ct);
        await NotifyActiveSessionLoadoutChangedAsync(playerId, ct);
        return await GetLoadoutAsync(playerId, ct);
    }

    private async Task NotifyActiveSessionLoadoutChangedAsync(Guid playerId, CancellationToken ct)
    {
        var state = await stateStore.GetPlayerStateAsync(playerId, ct);
        if (state is null)
            return;

        var loadout = await GetLoadoutAsync(playerId, ct);
        if (loadout.IsSuccess)
            await realtime.BroadcastAvatarUpdatedAsync(state.SessionId, playerId, loadout.Value, ct);
    }

    private static string NormalizeHex(string? hex, string fallback)
    {
        if (string.IsNullOrWhiteSpace(hex)) return fallback;
        var trimmed = hex.Trim();
        return trimmed.StartsWith('#') && (trimmed.Length == 7 || trimmed.Length == 9) ? trimmed : fallback;
    }
}
