using System;
using System.Text;
using System.Threading.Tasks;
using Mata.Contracts.Accounts;
using Mata.Contracts.Sessions;
using Mata.Contracts.WorldState;
using UnityEngine;
using UnityEngine.Networking;

namespace Mata.UnityNetcode
{
    /// <summary>
    /// Lightweight Unity client & dedicated-server HTTP bridge to the Mata ASP.NET Core backend.
    /// Requires Mata.Contracts.dll (netstandard2.1) and Newtonsoft.Json / JsonUtility wrapper in Unity.
    /// </summary>
    public sealed class MataBackendClient : MonoBehaviour
    {
        [Header("Backend Connection")]
        [SerializeField] private string backendBaseUrl = "http://localhost:8080";
        [SerializeField] private string dedicatedServerSecret = "MATA_DEV_UNITY_NETCODE_SERVER_SECRET_CHANGE_ME";

        public string? AccessToken { get; private set; }
        public Guid CurrentAccountId { get; private set; }
        public Guid CurrentPlayerId { get; private set; }

        public async Task<AuthResponse?> LoginAsync(string identifier, string password)
        {
            var req = new LoginRequest { Identifier = identifier, Password = password, DeviceInfo = SystemInfo.deviceModel };
            var res = await SendJsonAsync<LoginRequest, AuthResponse>("/api/v1/accounts/login", "POST", req, includeAuth: false);
            if (res != null)
            {
                AccessToken = res.AccessToken;
                CurrentAccountId = res.Account.AccountId;
                CurrentPlayerId = res.Account.PlayerId;
            }
            return res;
        }

        public Task<JoinSessionResponse?> MatchmakeOpenWorldAsync(string preferredZoneId = "4kilo-square")
        {
            var req = new MatchmakeRequest
            {
                Mode = SessionMode.OpenWorld,
                PreferredZoneId = preferredZoneId
            };
            return SendJsonAsync<MatchmakeRequest, JoinSessionResponse>("/api/v1/sessions/matchmake", "POST", req, includeAuth: true);
        }

        public Task<DedicatedServerHeartbeatResponse?> SendServerHeartbeatAsync(DedicatedServerHeartbeatRequest req) =>
            SendJsonAsync<DedicatedServerHeartbeatRequest, DedicatedServerHeartbeatResponse>(
                "/api/v1/internal/netcode/servers/heartbeat", "POST", req, includeAuth: false, isServerCall: true);

        public Task<ValidateJoinTicketResponse?> ValidateJoinTicketAsync(ValidateJoinTicketRequest req) =>
            SendJsonAsync<ValidateJoinTicketRequest, ValidateJoinTicketResponse>(
                "/api/v1/internal/netcode/validate-ticket", "POST", req, includeAuth: false, isServerCall: true);

        public Task<PlayerStateBatchUpdateResponse?> SendStateBatchAsync(PlayerStateBatchUpdateRequest req) =>
            SendJsonAsync<PlayerStateBatchUpdateRequest, PlayerStateBatchUpdateResponse>(
                "/api/v1/internal/netcode/state-batch", "POST", req, includeAuth: false, isServerCall: true);

        public Task NotifyPlayerLeftAsync(Guid sessionId, PlayerLeaveSessionRequest req) =>
            SendJsonAsync<PlayerLeaveSessionRequest, object>(
                $"/api/v1/internal/netcode/sessions/{sessionId}/player-left", "POST", req, includeAuth: false, isServerCall: true);

        private async Task<TResponse?> SendJsonAsync<TRequest, TResponse>(
            string path,
            string method,
            TRequest payload,
            bool includeAuth,
            bool isServerCall = false) where TResponse : class
        {
            var json = JsonUtility.ToJson(payload);
            using var request = new UnityWebRequest($"{backendBaseUrl.TrimEnd('/')}{path}", method);
            byte[] bodyRaw = Encoding.UTF8.GetBytes(json);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            if (includeAuth && !string.IsNullOrEmpty(AccessToken))
                request.SetRequestHeader("Authorization", $"Bearer {AccessToken}");

            if (isServerCall)
                request.SetRequestHeader("X-Server-Secret", dedicatedServerSecret);

            var op = request.SendWebRequest();
            while (!op.isDone)
                await Task.Yield();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning($"[MataBackendClient] {method} {path} failed: {request.responseCode} {request.error}");
                return null;
            }

            var rawResponse = request.downloadHandler.text;
            if (string.IsNullOrWhiteSpace(rawResponse))
                return null;

            return JsonUtility.FromJson<TResponse>(rawResponse);
        }
    }
}
