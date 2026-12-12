using Mata.Contracts.WorldState;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Mata.UnityNetcode
{
    /// <summary>
    /// Attached to the networked Player prefab. Replicates live campus zone, vitals,
    /// movement mode, and avatar customization payload across Unity Netcode clients.
    /// </summary>
    public sealed class MataPlayerStateSync : NetworkBehaviour
    {
        public NetworkVariable<FixedString64Bytes> PlayerId = new();
        public NetworkVariable<FixedString64Bytes> DisplayName = new();
        public NetworkVariable<FixedString64Bytes> ZoneId = new("4kilo-square");
        public NetworkVariable<MovementState> Movement = new(MovementState.Idle);
        public NetworkVariable<float> Health = new(100f);
        public NetworkVariable<float> Energy = new(100f);
        public NetworkVariable<float> Hunger = new(100f);
        public NetworkVariable<FixedString512Bytes> AvatarLoadoutSummary = new();

        [SerializeField] private MataAvatarApplier? avatarApplier;

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                var manager = FindFirstObjectByType<MataNetworkSessionManager>();
                if (manager != null && manager.TryGetBootstrap(OwnerClientId, out var bootstrap))
                {
                    PlayerId.Value = bootstrap.PlayerId.ToString("N");
                    DisplayName.Value = bootstrap.Profile.DisplayName;
                    ZoneId.Value = bootstrap.SpawnZoneId;
                    AvatarLoadoutSummary.Value = JsonUtility.ToJson(bootstrap.AvatarLoadout);
                }
            }

            AvatarLoadoutSummary.OnValueChanged += OnAvatarLoadoutChanged;
            if (!string.IsNullOrEmpty(AvatarLoadoutSummary.Value.ToString()))
                avatarApplier?.ApplyJson(AvatarLoadoutSummary.Value.ToString());
        }

        public override void OnNetworkDespawn()
        {
            AvatarLoadoutSummary.OnValueChanged -= OnAvatarLoadoutChanged;
        }

        private void OnAvatarLoadoutChanged(FixedString512Bytes _, FixedString512Bytes next)
        {
            avatarApplier?.ApplyJson(next.ToString());
        }

        [ServerRpc]
        public void ReportZoneTransitionServerRpc(string newZoneId, MovementState newMovementState)
        {
            ZoneId.Value = newZoneId;
            Movement.Value = newMovementState;
        }
    }
}
