using System;
using System.Collections.Generic;
using Mata.Contracts.Avatars;
using UnityEngine;

namespace Mata.UnityNetcode
{
    /// <summary>
    /// Applies PostgreSQL-backed AvatarCustomization and EquippedItems onto a Unity character rig.
    /// Map your prefab/Addressables keys (e.g., cloth_jacket_hoodie_aait) in slotBindings.
    /// </summary>
    public sealed class MataAvatarApplier : MonoBehaviour
    {
        [Serializable]
        public struct SlotAnchor
        {
            public EquipmentSlot slot;
            public Transform anchor;
        }

        [SerializeField] private Transform characterRoot = null!;
        [SerializeField] private Renderer? skinRenderer;
        [SerializeField] private List<SlotAnchor> slotAnchors = new();

        private readonly Dictionary<EquipmentSlot, GameObject> _spawnedGear = new();

        public void ApplyJson(string loadoutJson)
        {
            if (string.IsNullOrWhiteSpace(loadoutJson))
                return;

            var loadout = JsonUtility.FromJson<PlayerAvatarLoadoutDto>(loadoutJson);
            if (loadout != null)
                Apply(loadout);
        }

        public void Apply(PlayerAvatarLoadoutDto loadout)
        {
            if (characterRoot != null && loadout.Customization != null)
            {
                float h = Mathf.Clamp(loadout.Customization.HeightScale, 0.75f, 1.25f);
                characterRoot.localScale = new Vector3(h, h, h);

                if (skinRenderer != null && ColorUtility.TryParseHtmlString(loadout.Customization.SkinToneHex, out var skinColor))
                    skinRenderer.material.color = skinColor;
            }

            foreach (var go in _spawnedGear.Values)
            {
                if (go != null) Destroy(go);
            }
            _spawnedGear.Clear();

            if (loadout.EquippedItems == null) return;

            foreach (var eq in loadout.EquippedItems)
            {
                var anchor = FindAnchor(eq.Slot);
                if (anchor == null || string.IsNullOrWhiteSpace(eq.PrefabAssetKey))
                    continue;

                var prefab = Resources.Load<GameObject>($"Clothing/{eq.PrefabAssetKey}");
                if (prefab == null) continue;

                var instance = Instantiate(prefab, anchor);
                if (ColorUtility.TryParseHtmlString(eq.EquippedColorHex, out var tint))
                {
                    foreach (var r in instance.GetComponentsInChildren<Renderer>())
                        r.material.color = tint;
                }
                _spawnedGear[eq.Slot] = instance;
            }
        }

        private Transform? FindAnchor(EquipmentSlot slot)
        {
            foreach (var s in slotAnchors)
            {
                if (s.slot == slot)
                    return s.anchor;
            }
            return null;
        }
    }
}
