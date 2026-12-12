using System.Text.Json;
using Mata.Application.Abstractions.Persistence;
using Mata.Contracts.Avatars;
using Mata.Contracts.Economy;
using Mata.Contracts.Profiles;
using Mata.Domain.Entities.Avatars;
using Mata.Domain.Entities.Economy;
using Mata.Domain.Entities.Profiles;
using Mata.Shared;
using Microsoft.EntityFrameworkCore;

namespace Mata.Application.Common;

public static class WalletLedgerHelper
{
    public const long DailyEarnedCreditsSoftCap = 100_000;

    public static async Task<Result<WalletTransaction>> ApplyCreditDeltaAsync(
        IMataDbContext db,
        Guid playerId,
        CurrencyType currencyType,
        long amount,
        TransactionType transactionType,
        string description,
        DateTimeOffset now,
        string? referenceId = null,
        string? idempotencyKey = null,
        CancellationToken ct = default)
    {
        if (!string.IsNullOrWhiteSpace(idempotencyKey))
        {
            var existing = await db.WalletTransactions
                .FirstOrDefaultAsync(t => t.PlayerId == playerId && t.IdempotencyKey == idempotencyKey, ct);
            if (existing is not null)
                return existing;
        }

        var wallet = await db.PlayerWallets.FirstOrDefaultAsync(w => w.PlayerId == playerId, ct);
        if (wallet is null)
            return AppError.NotFound("economy.wallet_not_found", "Player wallet was not found.");

        if (now >= wallet.DailyResetAt)
        {
            wallet.DailyEarnedCredits = 0;
            wallet.DailyResetAt = now.Date.AddDays(1);
        }

        long balanceAfter;
        if (currencyType == CurrencyType.Credits)
        {
            if (amount < 0 && wallet.CreditsBalance + amount < 0)
                return AppError.Validation("economy.insufficient_credits", "Insufficient campus credits balance.");

            if (amount > 0 && (transactionType == TransactionType.GigWage || transactionType == TransactionType.QuestReward))
            {
                if (wallet.DailyEarnedCredits + amount > DailyEarnedCreditsSoftCap)
                    return AppError.Validation("economy.daily_cap_reached", "Daily earned campus credits limit reached.");
                wallet.DailyEarnedCredits += amount;
            }

            wallet.CreditsBalance += amount;
            balanceAfter = wallet.CreditsBalance;
        }
        else
        {
            if (amount < 0 && wallet.TokensBalance + amount < 0)
                return AppError.Validation("economy.insufficient_tokens", "Insufficient campus tokens balance.");

            wallet.TokensBalance += amount;
            balanceAfter = wallet.TokensBalance;
        }

        wallet.Version++;
        wallet.UpdatedAt = now;

        var tx = new WalletTransaction
        {
            WalletId = wallet.Id,
            PlayerId = playerId,
            CurrencyType = currencyType,
            Amount = amount,
            BalanceAfter = balanceAfter,
            TransactionType = transactionType,
            ReferenceId = referenceId,
            IdempotencyKey = string.IsNullOrWhiteSpace(idempotencyKey) ? null : idempotencyKey,
            Description = description,
            CreatedAt = now
        };

        db.WalletTransactions.Add(tx);
        return tx;
    }
}

public static class DomainMappers
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static PrivacySettingsDto ParsePrivacy(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new PrivacySettingsDto();
        try
        {
            return JsonSerializer.Deserialize<PrivacySettingsDto>(json, JsonOptions) ?? new PrivacySettingsDto();
        }
        catch
        {
            return new PrivacySettingsDto();
        }
    }

    public static string SerializePrivacy(PrivacySettingsDto dto) =>
        JsonSerializer.Serialize(dto, JsonOptions);

    public static Dictionary<string, float> ParseSliders(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new Dictionary<string, float>();
        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, float>>(json, JsonOptions) ?? new Dictionary<string, float>();
        }
        catch
        {
            return new Dictionary<string, float>();
        }
    }

    public static string SerializeSliders(Dictionary<string, float>? sliders) =>
        JsonSerializer.Serialize(sliders ?? new Dictionary<string, float>(), JsonOptions);

    public static PlayerProfileDto ToProfileDto(PlayerProfile profile, bool isOnline = false, string? currentZoneId = null)
    {
        var privacy = ParsePrivacy(profile.PrivacySettingsJson);
        return new PlayerProfileDto
        {
            PlayerId = profile.Id,
            Username = profile.Account?.Username ?? string.Empty,
            DisplayName = profile.DisplayName,
            Bio = profile.Bio,
            Department = profile.Department,
            AcademicYear = profile.AcademicYear,
            CampusAffiliation = profile.Account?.CampusAffiliation ?? Contracts.Accounts.CampusAffiliation.FourKilo,
            UniversityVerified = profile.Account?.UniversityVerified ?? false,
            Level = profile.Level,
            ExperiencePoints = profile.ExperiencePoints,
            ReputationScore = profile.ReputationScore,
            AcademicStanding = profile.AcademicStanding,
            HomeZoneId = profile.HomeZoneId,
            CurrentTitle = profile.CurrentTitle,
            QuestsCompleted = profile.QuestsCompleted,
            GigsCompleted = profile.GigsCompleted,
            DistanceTraveledMeters = profile.DistanceTraveledMeters,
            Privacy = privacy,
            IsOnline = privacy.ShowOnlineStatus && isOnline,
            CurrentZoneId = privacy.ShowOnlineStatus ? currentZoneId : null
        };
    }

    public static AvatarCustomizationDto ToAvatarDto(AvatarCustomization avatar) => new()
    {
        PlayerId = avatar.PlayerId,
        BodyType = avatar.BodyType,
        HeightScale = avatar.HeightScale,
        SkinToneHex = avatar.SkinToneHex,
        FacePresetId = avatar.FacePresetId,
        EyeStyleId = avatar.EyeStyleId,
        EyeColorHex = avatar.EyeColorHex,
        EyebrowStyleId = avatar.EyebrowStyleId,
        HairStyleId = avatar.HairStyleId,
        HairColorHex = avatar.HairColorHex,
        FacialHairStyleId = avatar.FacialHairStyleId,
        VoicePitch = avatar.VoicePitch,
        AnimationStyleId = avatar.AnimationStyleId,
        CustomSliders = ParseSliders(avatar.CustomSlidersJson),
        UpdatedAt = avatar.UpdatedAt
    };

    public static ClothingItemDto ToClothingDto(ClothingItem item) => new()
    {
        Id = item.Id,
        Code = item.Code,
        Name = item.Name,
        Description = item.Description,
        Category = item.Category,
        Slot = item.Slot,
        PrefabAssetKey = item.PrefabAssetKey,
        MaterialVariant = item.MaterialVariant,
        DefaultColorHex = item.DefaultColorHex,
        SupportsColorTint = item.SupportsColorTint,
        Rarity = item.Rarity,
        PriceCredits = item.PriceCredits,
        RequiredLevel = item.RequiredLevel,
        IsTradable = item.IsTradable,
        IsStarterItem = item.IsStarterItem
    };

    public static EquippedItemDto ToEquippedDto(EquippedItem eq) => new()
    {
        EquippedItemId = eq.Id,
        PlayerInventoryItemId = eq.PlayerInventoryItemId,
        ClothingItemId = eq.ClothingItemId,
        ClothingCode = eq.ClothingItem?.Code ?? string.Empty,
        ClothingName = eq.ClothingItem?.Name ?? string.Empty,
        Slot = eq.Slot,
        PrefabAssetKey = eq.ClothingItem?.PrefabAssetKey ?? string.Empty,
        MaterialVariant = eq.ClothingItem?.MaterialVariant ?? "default",
        EquippedColorHex = eq.EquippedColorHex,
        EquippedAt = eq.EquippedAt
    };

    public static PlayerInventoryItemDto ToInventoryDto(PlayerInventoryItem inv, HashSet<Guid> equippedInventoryIds)
    {
        var isClothing = inv.ItemKind == InventoryItemKind.Clothing;
        return new PlayerInventoryItemDto
        {
            InventoryItemId = inv.Id,
            PlayerId = inv.PlayerId,
            ItemKind = inv.ItemKind,
            ClothingItemId = inv.ClothingItemId,
            WorldItemId = inv.WorldItemId,
            Code = isClothing ? inv.ClothingItem?.Code ?? string.Empty : inv.WorldItem?.Code ?? string.Empty,
            Name = isClothing ? inv.ClothingItem?.Name ?? string.Empty : inv.WorldItem?.Name ?? string.Empty,
            Description = isClothing ? inv.ClothingItem?.Description ?? string.Empty : inv.WorldItem?.Description ?? string.Empty,
            Quantity = inv.Quantity,
            CustomColorHex = inv.CustomColorHex,
            Slot = inv.ClothingItem?.Slot,
            ClothingCategory = inv.ClothingItem?.Category,
            PrefabAssetKey = inv.ClothingItem?.PrefabAssetKey,
            IsEquipped = equippedInventoryIds.Contains(inv.Id),
            IsTradable = isClothing ? (inv.ClothingItem?.IsTradable ?? false) : (inv.WorldItem?.IsTradable ?? false),
            IsLocked = inv.IsLocked,
            AcquiredSource = inv.AcquiredSource,
            AcquiredAt = inv.AcquiredAt
        };
    }
}
