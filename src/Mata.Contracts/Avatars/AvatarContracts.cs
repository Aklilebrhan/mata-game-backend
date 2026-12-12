using System;
using System.Collections.Generic;

namespace Mata.Contracts.Avatars
{
    public enum BodyType
    {
        Slim = 0,
        Athletic = 1,
        Average = 2,
        Broad = 3
    }

    public enum ClothingCategory
    {
        Top = 0,
        Bottom = 1,
        Footwear = 2,
        Outerwear = 3,
        Headwear = 4,
        Eyewear = 5,
        Backpack = 6,
        Accessory = 7,
        CampusUniform = 8
    }

    public enum EquipmentSlot
    {
        Head = 0,
        Eyes = 1,
        Torso = 2,
        Jacket = 3,
        Legs = 4,
        Feet = 5,
        Back = 6,
        Wrist = 7,
        Badge = 8
    }

    public enum ItemRarity
    {
        Common = 0,
        Uncommon = 1,
        Rare = 2,
        Epic = 3,
        CampusExclusive = 4
    }

    public enum InventoryItemKind
    {
        Clothing = 0,
        WorldItem = 1
    }

    public sealed class AvatarCustomizationDto
    {
        public Guid PlayerId { get; set; }
        public BodyType BodyType { get; set; }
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
        public Dictionary<string, float> CustomSliders { get; set; } = new Dictionary<string, float>();
        public DateTimeOffset UpdatedAt { get; set; }
    }

    public sealed class UpdateAvatarCustomizationRequest
    {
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
        public Dictionary<string, float> CustomSliders { get; set; } = new Dictionary<string, float>();
    }

    public sealed class ClothingItemDto
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public ClothingCategory Category { get; set; }
        public EquipmentSlot Slot { get; set; }
        public string PrefabAssetKey { get; set; } = string.Empty;
        public string MaterialVariant { get; set; } = string.Empty;
        public string DefaultColorHex { get; set; } = "#FFFFFF";
        public bool SupportsColorTint { get; set; }
        public ItemRarity Rarity { get; set; }
        public long PriceCredits { get; set; }
        public int RequiredLevel { get; set; }
        public bool IsTradable { get; set; }
        public bool IsStarterItem { get; set; }
    }

    public sealed class PlayerInventoryItemDto
    {
        public Guid InventoryItemId { get; set; }
        public Guid PlayerId { get; set; }
        public InventoryItemKind ItemKind { get; set; }
        public Guid? ClothingItemId { get; set; }
        public Guid? WorldItemId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public string? CustomColorHex { get; set; }
        public EquipmentSlot? Slot { get; set; }
        public ClothingCategory? ClothingCategory { get; set; }
        public string? PrefabAssetKey { get; set; }
        public bool IsEquipped { get; set; }
        public bool IsTradable { get; set; }
        public bool IsLocked { get; set; }
        public string AcquiredSource { get; set; } = string.Empty;
        public DateTimeOffset AcquiredAt { get; set; }
    }

    public sealed class EquippedItemDto
    {
        public Guid EquippedItemId { get; set; }
        public Guid PlayerInventoryItemId { get; set; }
        public Guid ClothingItemId { get; set; }
        public string ClothingCode { get; set; } = string.Empty;
        public string ClothingName { get; set; } = string.Empty;
        public EquipmentSlot Slot { get; set; }
        public string PrefabAssetKey { get; set; } = string.Empty;
        public string MaterialVariant { get; set; } = string.Empty;
        public string EquippedColorHex { get; set; } = "#FFFFFF";
        public DateTimeOffset EquippedAt { get; set; }
    }

    public sealed class EquipClothingRequest
    {
        public Guid PlayerInventoryItemId { get; set; }
        public string? ColorTintHex { get; set; }
    }

    public sealed class PlayerAvatarLoadoutDto
    {
        public AvatarCustomizationDto Customization { get; set; } = new AvatarCustomizationDto();
        public List<EquippedItemDto> EquippedItems { get; set; } = new List<EquippedItemDto>();
    }
}
