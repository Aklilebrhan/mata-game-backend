using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Mata.Contracts.Sessions;
using Mata.Contracts.WorldState;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace Mata.UnityNetcode
{
    /// <summary>
    /// Dedicated Game Server & Client coordinator bridging Unity Netcode for GameObjects (NGO)
    /// with the Mata ASP.NET Core + PostgreSQL + Redis backend.
    /// </summary>
    public sealed class MataNetworkSessionManager : MonoBehaviour
    {
        [SerializeField] private MataBackendClient backendClient = null!;
        [SerializeField] private string serverKey = "default-local-ngo";
        [SerializeField] private string publicHost = "127.0.0.1";
        [SerializeField] private ushort udpPort = 7777;
        [SerializeField] private Guid activeSessionId;
        [SerializeField] private float heartbeatIntervalSeconds = 10f;
        [SerializeField] private float stateFlushIntervalSeconds = 0.5f;

        private readonly Dictionary<ulong, NetcodePlayerBootstrapDto> _connectedPlayers = new();
        private float _heartbeatTimer;
        private float _stateFlushTimer;

        public void StartDedicatedServer(Guid sessionId)
        {
            activeSessionId = sessionId;
            var nm = NetworkManager.Singleton;
            nm.NetworkConfig.ConnectionApproval = true;
            nm.ConnectionApprovalCallback = OnConnectionApproval;
            nm.OnClientDisconnectCallback += OnClientDisconnected;

            if (nm.TryGetComponent<UnityTransport>(out var utp))
                utp.SetConnectionData("0.0.0.0", udpPort);

            nm.StartServer();
            Debug.Log($"[MataNGO] Dedicated server started on UDP:{udpPort} for session {activeSessionId}");
        }

        public async Task JoinAsClientAsync(string preferredZoneId = "4kilo-square")
        {
            var ticket = await backendClient.MatchmakeOpenWorldAsync(preferredZoneId);
            if (ticket == null)
            {
                Debug.LogError("[MataNGO] Matchmaking failed.");
                return;
            }

            activeSessionId = ticket.SessionId;
            var nm = NetworkManager.Singleton;
            if (nm.TryGetComponent<UnityTransport>(out var utp))
                utp.SetConnectionData(ticket.ServerHost, (ushort)ticket.UdpPort);

            nm.NetworkConfig.ConnectionData = Encoding.UTF8.GetBytes(ticket.JoinTicket);
            nm.StartClient();
        }

        private async void OnConnectionApproval(
            NetworkManager.ConnectionApprovalRequest request,
            NetworkManager.ConnectionApprovalResponse response)
        {
            response.Pending = true;
            var ticket = Encoding.UTF8.GetString(request.Payload ?? Array.Empty<byte>());

            var validation = await backendClient.ValidateJoinTicketAsync(new ValidateJoinTicketRequest
            {
                JoinTicket = ticket,
                SessionId = activeSessionId,
                ServerKey = serverKey
            });

            if (validation == null || !validation.IsValid || validation.Player == null)
            {
                response.Approved = false;
                response.Reason = validation?.RejectReason ?? "Invalid join ticket.";
                response.Pending = false;
                return;
            }

            _connectedPlayers[request.ClientNetworkId] = validation.Player;
            response.Approved = true;
            response.CreatePlayerObject = true;
            response.Position = new Vector3(validation.Player.SpawnX, validation.Player.SpawnY, validation.Player.SpawnZ);
            response.Rotation = Quaternion.Euler(0f, validation.Player.SpawnRotY, 0f);
            response.Pending = false;
        }

        private async void OnClientDisconnected(ulong clientId)
        {
            if (!_connectedPlayers.Remove(clientId, out var player))
                return;

            var playerObj = NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client)
                ? client.PlayerObject
                : null;

            var pos = playerObj != null ? playerObj.transform.position : Vector3.zero;
            var rotY = playerObj != null ? playerObj.transform.eulerAngles.y : 0f;
            var sync = playerObj != null ? playerObj.GetComponent<MataPlayerStateSync>() : null;

            await backendClient.NotifyPlayerLeftAsync(activeSessionId, new PlayerLeaveSessionRequest
            {
                PlayerId = player.PlayerId,
                Reason = "ClientDisconnected",
                LastZoneId = sync != null ? sync.ZoneId.Value.ToString() : player.SpawnZoneId,
                PosX = pos.x,
                PosY = pos.y,
                PosZ = pos.z,
                RotationY = rotY,
                Health = sync != null ? sync.Health.Value : 100f,
                Energy = sync != null ? sync.Energy.Value : 100f,
                Hunger = sync != null ? sync.Hunger.Value : 100f
            });
        }

        private void Update()
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer)
                return;

            _heartbeatTimer += Time.deltaTime;
            if (_heartbeatTimer >= heartbeatIntervalSeconds)
            {
                _heartbeatTimer = 0f;
                _ = SendHeartbeatAndProcessKicksAsync();
            }

            _stateFlushTimer += Time.deltaTime;
            if (_stateFlushTimer >= stateFlushIntervalSeconds)
            {
                _stateFlushTimer = 0f;
                _ = FlushPlayerStatesToRedisAsync();
            }
        }

        private async Task SendHeartbeatAndProcessKicksAsync()
        {
            var res = await backendClient.SendServerHeartbeatAsync(new DedicatedServerHeartbeatRequest
            {
                ServerKey = serverKey,
                PublicHost = publicHost,
                UdpPort = udpPort,
                Status = ServerNodeStatus.Healthy,
                CurrentPlayers = _connectedPlayers.Count,
                MaxPlayers = 128,
                ActiveSessionIds = new List<Guid> { activeSessionId }
            });

            if (res == null || res.KickPlayerIds.Count == 0)
                return;

            var kickSet = new HashSet<Guid>(res.KickPlayerIds);
            foreach (var kvp in _connectedPlayers)
            {
                if (kickSet.Contains(kvp.Value.PlayerId))
                    NetworkManager.Singleton.DisconnectClient(kvp.Key, "Removed by campus moderation.");
            }
        }

        private async Task FlushPlayerStatesToRedisAsync()
        {
            if (_connectedPlayers.Count == 0)
                return;

            var batch = new PlayerStateBatchUpdateRequest
            {
                SessionId = activeSessionId,
                ServerKey = serverKey
            };

            foreach (var (clientId, bootstrap) in _connectedPlayers)
            {
                if (!NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client) || client.PlayerObject == null)
                    continue;

                var t = client.PlayerObject.transform;
                var sync = client.PlayerObject.GetComponent<MataPlayerStateSync>();

                batch.States.Add(new PlayerRealTimeStateDto
                {
                    PlayerId = bootstrap.PlayerId,
                    SessionId = activeSessionId,
                    DisplayName = bootstrap.Profile.DisplayName,
                    ZoneId = sync != null ? sync.ZoneId.Value.ToString() : bootstrap.SpawnZoneId,
                    X = t.position.x,
                    Y = t.position.y,
                    Z = t.position.z,
                    RotationY = t.eulerAngles.y,
                    MovementState = sync != null ? sync.Movement.Value : MovementState.Idle,
                    Health = sync != null ? sync.Health.Value : 100f,
                    Energy = sync != null ? sync.Energy.Value : 100f,
                    Hunger = sync != null ? sync.Hunger.Value : 100f,
                    NetworkTick = NetworkManager.Singleton.ServerTime.Tick
                });
            }

            if (batch.States.Count > 0)
                await backendClient.SendStateBatchAsync(batch);
        }

        public bool TryGetBootstrap(ulong clientNetworkId, out NetcodePlayerBootstrapDto bootstrap) =>
            _connectedPlayers.TryGetValue(clientNetworkId, out bootstrap);
    }
}
