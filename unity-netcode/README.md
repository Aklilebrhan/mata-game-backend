# Unity Netcode for GameObjects (NGO) Integration

This folder contains the C# bridge connecting your **Unity 2022.3 LTS / Unity 6** project (with **Unity Netcode for GameObjects**) to the **Mata ASP.NET Core + PostgreSQL + Redis** backend.

## Architecture Flow
1. **Player Auth & Matchmaking**: Unity client authenticates via `POST /api/v1/accounts/login` and calls `POST /api/v1/sessions/matchmake` (or `/join`), receiving a single-use Redis `JoinTicket`, server `ServerHost:UdpPort`, and spawn coordinates in **4 Kilo – 6 Kilo**.
2. **NGO Connection Approval**: Unity Dedicated Server runs `MataNetworkSessionManager.OnConnectionApproval`, sending the `JoinTicket` to `POST /api/v1/internal/netcode/validate-ticket` with `X-Server-Secret`.
3. **Authoritative Bootstrap**: The backend atomically consumes the Redis ticket and returns `NetcodePlayerBootstrapDto` containing the player's profile, PostgreSQL `AvatarCustomization` + `EquippedItems`, wallet balance, and last checkpoint coordinates.
4. **Live Sync**: Every 0.5s, the NGO server flushes batched `PlayerRealTimeStateDto` positions/zone transitions/vitals to `POST /api/v1/internal/netcode/state-batch` (anti-cheat validated -> stored in Redis + spatial grid -> broadcast via SignalR `/hubs/world`).
5. **Disconnect Persistence**: On NGO disconnect, `POST /api/v1/internal/netcode/sessions/{sessionId}/player-left` checkpoints the player's last zone & coordinates back into PostgreSQL.

## Setup in Unity
1. Build `Mata.Contracts` for `netstandard2.1`:
   ```bash
   dotnet build src/Mata.Contracts/Mata.Contracts.csproj -c Release -f netstandard2.1
   ```
2. Copy `src/Mata.Contracts/bin/Release/netstandard2.1/Mata.Contracts.dll` into `Assets/Plugins/Mata/` in Unity.
3. Copy `unity-netcode/Scripts/*.cs` into `Assets/Scripts/MataNetcode/`.
4. Attach `MataBackendClient` and `MataNetworkSessionManager` to your `NetworkManager` GameObject, and `MataPlayerStateSync` + `MataAvatarApplier` to your networked Player Prefab.
