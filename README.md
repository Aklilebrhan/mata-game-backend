# Mata Game Backend (4 Kilo – 6 Kilo University Open World)

Backend platform, multiplayer world management, and Unity Netcode integration for **Mata** — a GTA-style social life-simulation game for the university community spanning **4 Kilo (Arat Kilo)**, **5 Kilo (Amist Kilo)**, **6 Kilo (Sidist Kilo)**, and surrounding districts.

## Tech Stack
- **ASP.NET Core 9** (Modular Monolith Web API + SignalR real-time hubs + Rate Limiting + Health Checks + Prometheus `/metrics`)
- **PostgreSQL 17 + Entity Framework Core 9** (`Npgsql.EntityFrameworkCore.PostgreSQL`)
- **Redis 7** (`StackExchange.Redis` for sub-ms player state, spatial grid proximity queries, single-use Netcode join tickets, token revocation, and live counters)
- **Unity Netcode for GameObjects (NGO)** bridge scripts (`unity-netcode/`) + multi-targeted **`Mata.Contracts`** (`net9.0` & `netstandard2.1`)

## 12 Backend Modules Implemented
1. **Account Management** (`/api/v1/accounts`): Registration, JWT + rotating Refresh Tokens, logout/JTI revocation, password change, optional university email/student-ID verification badge, deletion requests.
2. **Player Profile** (`/api/v1/profiles`): Student department, academic year, XP leveling, campus standing, home zone, privacy settings, player search, leaderboard.
3. **Avatar & Customization Management** (`/api/v1/avatars`): PostgreSQL tables `avatar_customizations`, `clothing_items`, `player_inventory`, and `equipped_items` with slot enforcement, color tinting, starter outfits, and real-time SignalR loadout broadcasts.
4. **Multiplayer Session Management** (`/api/v1/sessions` & `/api/v1/internal/netcode`): Dedicated Unity Netcode server heartbeats, session creation, matchmaking, one-time Redis join tickets, authoritative bootstrap payloads, disconnect checkpoints.
5. **Real-Time Player State Management** (`/api/v1/world-state` & `/hubs/world`): Hot Redis state hashes, spatial grid proximity queries, zone populations, batched NGO state ingestion with speed/teleport anti-cheat checks.
6. **Social & Friendship Management** (`/api/v1/social`): Friend requests, accept/decline/unfriend, live Redis friend presence/location (privacy-aware), blocking (severs friendships & chat), following.
7. **Community & Messaging** (`/api/v1/communities`, `/api/v1/messages`, `/hubs/chat`): University clubs/study groups/crews, direct messages, community channels, zone proximity channels, mute & banned-term checks.
8. **NPC & World Interaction Management** (`/api/v1/world`): Seeded 4 Kilo – 6 Kilo zones (`4kilo-square`, `4kilo-cncs`, `5kilo-aait`, `5kilo-dorms-market`, `6kilo-main`, `6kilo-gate-entoto`, `piazza-link`), landmarks, scheduled NPCs, campus quests, part-time gig shifts, library/lecture study sessions, and 4K–6K Bajaj/minibus transit.
9. **Economy & Inventory Management** (`/api/v1/economy`): Atomic wallet & immutable ledger (`CampusCredits` / `Tokens`), idempotent shop purchases, consumable items affecting live Redis vitals, credit transfers, and atomic P2P trades.
10. **Notification Management** (`/api/v1/notifications`, `/hubs/notifications`): Real-time SignalR push + persistent notifications + per-category user preferences.
11. **Moderation & Security Management** (`/api/v1/moderation`): Player reporting, moderator queue & resolution, warnings/mutes/suspensions/bans (with immediate Redis revocation + NGO kick queue), banned-terms list, security audit logs.
12. **Analytics & Monitoring** (`/api/v1/analytics`, `/health/live`, `/health/ready`, `/metrics`): Event ingestion (single & batch), 24h overview & 4K–6K live zone heatmap, health checks, Prometheus text metrics.

## Quick Start

### Option A: Docker Compose (PostgreSQL + Redis + Redis Insight + API)
```bash
cp .env.example .env
docker compose up -d --build
```
- **API & Swagger UI**: `http://localhost:8080/swagger`
- **Redis Insight**: `http://localhost:5540` (pre-connected to `Mata-Redis`)
- **Postman Collection & Environment**: [postman/MataGameBackend.postman_collection.json](postman/MataGameBackend.postman_collection.json) and [postman/MataLocal.postman_environment.json](postman/MataLocal.postman_environment.json)
- **Full Testing Guide**: [docs/TESTING_GUIDE.md](docs/TESTING_GUIDE.md) and [scripts/verify-testing-env.ps1](scripts/verify-testing-env.ps1)

### Option B: Local .NET 9 Development
1. Ensure PostgreSQL and Redis are running (or run only DB/Redis via Docker: `docker compose up -d postgres redis`).
2. Build & test:
   ```bash
   dotnet build MataGameBackend.sln
   dotnet test MataGameBackend.sln
   ```
3. Run the API:
   ```bash
   dotnet run --project src/Mata.Api/Mata.Api.csproj
   ```

### EF Core Migrations (PostgreSQL)
```bash
dotnet ef migrations add InitialSchema --project src/Mata.Infrastructure --startup-project src/Mata.Api
dotnet ef database update --project src/Mata.Infrastructure --startup-project src/Mata.Api
```

### Unity Netcode Setup
See [unity-netcode/README.md](unity-netcode/README.md) for instructions on importing `Mata.Contracts.dll` (`netstandard2.1`) and the NGO integration scripts into Unity.
