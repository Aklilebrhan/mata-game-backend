# Mata Backend Testing Environment Guide

This testing setup connects **Docker Compose**, **PostgreSQL**, **EF Core Migrations**, **Redis + Redis Insight**, **Swagger/OpenAPI**, **Postman**, and **xUnit**.

---

## 1. Start the Stack (Docker Compose)
```powershell
docker compose up -d --build
```
Services started:
- **PostgreSQL 17** (`localhost:5432`, db `mata_game`, user `mata_admin`, password `mata_dev_password_change_me`)
- **Redis 7** (`localhost:6379`)
- **Redis Insight** (`http://localhost:5540`) — pre-connected to `Mata-Redis` (`redis:6379`)
- **Mata.Api** (`http://localhost:8080`) — automatically applies EF Core migrations and seeds the 4 Kilo – 6 Kilo world on startup

*(To run `Mata.Api` locally from IDE/terminal instead of the `api` container, run `docker compose up -d postgres redis redisinsight` and then `dotnet run --project src/Mata.Api/Mata.Api.csproj`.)*

---

## 2. Swagger / OpenAPI (Explore & Test Endpoints)
- Open: **`http://localhost:8080/swagger`**
- Click **Authorize**:
  - For player routes: paste the `accessToken` returned by `POST /api/v1/accounts/register` or `POST /api/v1/accounts/login`.
  - For Unity Netcode server routes (`/api/v1/internal/netcode/*`): paste `MATA_DEV_UNITY_NETCODE_SERVER_SECRET_CHANGE_ME` under `DedicatedServer` (`X-Server-Secret`).

---

## 3. Postman (Create & Run API Requests)
Import both files from `postman/`:
1. [MataGameBackend.postman_collection.json](../postman/MataGameBackend.postman_collection.json)
2. [MataLocal.postman_environment.json](../postman/MataLocal.postman_environment.json)

Select **Mata Local Testing Environment** in the top-right corner of Postman and run requests in order (or use **Collection Runner**). Test scripts automatically capture `accessToken`, `playerId`, `sessionId`, `joinTicket`, `npcId`, `listingId`, `communityId`, `channelId`, and `friendshipId` across steps.

---

## 4. EF Core Migrations (Verify Database Schema & Updates)
Local `dotnet-ef` (`9.0.5`) is registered in `dotnet-tools.json`.
```powershell
# Restore local dotnet-ef tool if on a fresh machine
dotnet tool restore

# List migrations and check pending/applied status
dotnet ef migrations list --project src/Mata.Infrastructure --startup-project src/Mata.Api

# Apply migrations to PostgreSQL
dotnet ef database update --project src/Mata.Infrastructure --startup-project src/Mata.Api

# Add a new migration after changing domain entities
dotnet ef migrations add YourMigrationName --project src/Mata.Infrastructure --startup-project src/Mata.Api --output-dir Migrations
```

---

## 5. PostgreSQL (Verify Persistent Data)
Inspect tables, migrations history, and live rows inside the running PostgreSQL container:
```powershell
# List all tables
docker exec -it mata-postgres psql -U mata_admin -d mata_game -c "\dt"

# Check EF Core migration history
docker exec -it mata-postgres psql -U mata_admin -d mata_game -c 'SELECT "MigrationId", "ProductVersion" FROM "__EFMigrationsHistory";'

# Inspect seeded 4 Kilo - 6 Kilo zones & NPCs
docker exec -it mata-postgres psql -U mata_admin -d mata_game -c 'SELECT "Id", "Name", "IsSafeZone" FROM world_zones;'
docker exec -it mata-postgres psql -U mata_admin -d mata_game -c 'SELECT "Code", "Name", "ZoneId" FROM npc_definitions;'

# Verify Module 3 avatar, clothing, inventory, and equipped tables after registering a player
docker exec -it mata-postgres psql -U mata_admin -d mata_game -c 'SELECT "Username", "Email", "CampusAffiliation" FROM accounts;'
docker exec -it mata-postgres psql -U mata_admin -d mata_game -c 'SELECT p."DisplayName", c."Name" AS equipped_item, e."Slot", e."EquippedColorHex" FROM equipped_items e JOIN player_profiles p ON p."Id" = e."PlayerId" JOIN clothing_items c ON c."Id" = e."ClothingItemId";'
```

---

## 6. Redis Insight (Inspect Redis Keys & Values)
- Open **`http://localhost:5540`** in your browser.
- Select **`Mata-Redis`** (`redis:6379`).
- After calling `Matchmake`, `Validate Join Ticket`, or `Ingest Player State Batch` in Swagger/Postman, refresh Redis Insight to inspect:
  - `player:state:{playerId}` — real-time position, zone, movement state, health/energy/hunger
  - `world:online` — active player set
  - `world:zone:4kilo-square` — players currently in that zone
  - `world:grid:{sessionId}:{cellX}:{cellZ}` — spatial proximity buckets
  - `netcode:ticket:{ticketId}` — short-lived 60s Netcode join tickets (deleted on consumption)

CLI equivalent:
```powershell
docker exec -it mata-redis redis-cli KEYS "*"
```

---

## 7. xUnit Automated Tests + Full Smoke Script
```powershell
# Run all unit and integration tests
dotnet test MataGameBackend.sln

# Run live Docker stack + Postgres + Redis + API smoke verification
.\scripts\verify-testing-env.ps1
```
