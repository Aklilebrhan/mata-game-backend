using Mata.Contracts.Avatars;
using Mata.Domain.Entities.Economy;
using Mata.Domain.Entities.Profiles;

namespace Mata.Domain.Entities.Avatars;

/// <summary>
/// PostgreSQL table: avatar_customizations
/// Stores body proportions, facial features, hair, voice, and custom slider JSON per player.
/// </summary>
public sealed class AvatarCustomization
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PlayerId { get; set; }
    public BodyType BodyType { get; set; } = BodyType.Average;
    public float HeightScale { get; set; } = 1.0f;
    public string SkinToneHex { get; set; } = "#8D5524";
    public string FacePresetId { get; set; } = "face_default_01";
    public string EyeStyleId { get; set; } = "eye_01";
    public string EyeColorHex { get; set; } = "#2B1B17";
    public string EyebrowStyleId { get; set; } = "brow_01";
    public string HairStyleId { get; set; } = "hair_short_01";
    public string HairColorHex { get; set; } = "#1A1A1A";
    public string FacialHairStyleId { get; set; } = "none";
    public float VoicePitch { get; set; } = 1.0f;
    public string AnimationStyleId { get; set; } = "walk_campus_casual";
    public string CustomSlidersJson { get; set; } = "{}";
    public DateTimeOffset UpdatedAt { get; set; }

    public PlayerProfile Player { get; set; } = null!;
}

/// <summary>
/// PostgreSQL table: clothing_items
/// Master catalog of wearable clothing, footwear, headwear, backpacks, and campus uniforms.
/// </summary>
public sealed class ClothingItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public ClothingCategory Category { get; set; }
    public EquipmentSlot Slot { get; set; }
    public string PrefabAssetKey { get; set; } = string.Empty;
    public string MaterialVariant { get; set; } = "default";
    public string DefaultColorHex { get; set; } = "#FFFFFF";
    public bool SupportsColorTint { get; set; } = true;
    public ItemRarity Rarity { get; set; } = ItemRarity.Common;
    public long PriceCredits { get; set; }
    public int RequiredLevel { get; set; } = 1;
    public bool IsTradable { get; set; } = true;
    public bool IsStarterItem { get; set; }
    public string MetadataJson { get; set; } = "{}";
}

/// <summary>
/// PostgreSQL table: player_inventory
/// Unified player-owned inventory storing both clothing items and consumable/world items.
/// </summary>
public sealed class PlayerInventoryItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PlayerId { get; set; }
    public InventoryItemKind ItemKind { get; set; }
    public Guid? ClothingItemId { get; set; }
    public Guid? WorldItemId { get; set; }
    public int Quantity { get; set; } = 1;
    public string? CustomColorHex { get; set; }
    public string AcquiredSource { get; set; } = "Starter";
    public bool IsLocked { get; set; }
    public DateTimeOffset AcquiredAt { get; set; }

    public PlayerProfile Player { get; set; } = null!;
    public ClothingItem? ClothingItem { get; set; }
    public WorldItem? WorldItem { get; set; }
    public EquippedItem? EquippedItem { get; set; }
}

/// <summary>
/// PostgreSQL table: equipped_items
/// Active equipment loadout per player with a unique constraint on (PlayerId, Slot).
/// </summary>
public sealed class EquippedItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PlayerId { get; set; }
    public EquipmentSlot Slot { get; set; }
    public Guid PlayerInventoryItemId { get; set; }
    public Guid ClothingItemId { get; set; }
    public string EquippedColorHex { get; set; } = "#FFFFFF";
    public DateTimeOffset EquippedAt { get; set; }

    public PlayerProfile Player { get; set; } = null!;
    public PlayerInventoryItem InventoryItem { get; set; } = null!;
    public ClothingItem ClothingItem { get; set; } = null!;
}
