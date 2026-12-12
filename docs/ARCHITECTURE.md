# Mata Backend Architecture

## Solution Structure
- `src/Mata.Shared`: Cross-cutting `Result`/`AppError`, `IClock`, `SecurityHelpers`, and `CampusWorldConstants` (zone keys, spatial grid cell size, anti-cheat bounds).
- `src/Mata.Contracts`: Zero-dependency POCO contracts multi-targeted to `net9.0` and `netstandard2.1` so both ASP.NET Core and Unity Netcode share identical DTOs.
- `src/Mata.Domain`: Aggregate entities across all 12 modules.
- `src/Mata.Application`: Business services, ledger & mapping helpers, persistence/caching/security/realtime abstractions.
- `src/Mata.Infrastructure`: EF Core `MataDbContext` (PostgreSQL), `CampusWorldSeeder`, `RedisRealTimeStateStore`, JWT/PBKDF2 security, `MataMetrics`, `ServerLivenessMonitorWorker`.
- `src/Mata.Api`: REST controllers, SignalR hubs (`/hubs/world`, `/hubs/chat`, `/hubs/notifications`), `DedicatedServerAuthHandler`, `JwtRevocationMiddleware`, rate limiting, health checks, and `/metrics`.
- `unity-netcode/`: Unity Netcode for GameObjects (NGO) C# integration scripts.

## 4 Kilo – 6 Kilo World Zones
| Zone ID | Area | Type | Coordinates (`X, Z` Spawn) | Safe Zone |
| --- | --- | --- | --- | --- |
| `piazza-link` | Surrounding | Commercial | `(0, 50)` | No |
| `4kilo-square` | Arat Kilo | Transit | `(0, 400)` | No |
| `4kilo-cncs` | Arat Kilo | Campus | `(40, 700)` | Yes |
| `5kilo-aait` | Amist Kilo | Campus | `(-25, 1150)` | Yes |
| `5kilo-dorms-market` | Amist Kilo | Dormitory | `(30, 1450)` | No |
| `6kilo-main` | Sidist Kilo | Campus | `(0, 1850)` | Yes |
| `6kilo-gate-entoto` | Sidist Kilo | Street | `(15, 2200)` | No |

## Module 3 PostgreSQL Schema
- `avatar_customizations` — 1:1 with `player_profiles` (`BodyType`, `HeightScale`, `SkinToneHex`, face/eye/hair presets, `CustomSlidersJson`).
- `clothing_items` — Wearable catalog (`Code`, `Category`, `Slot`, `PrefabAssetKey`, `MaterialVariant`, `DefaultColorHex`, `Rarity`, `PriceCredits`, `RequiredLevel`, `IsStarterItem`).
- `player_inventory` — Unified player ownership table linking `ClothingItemId` or `WorldItemId` (`Quantity`, `CustomColorHex`, `IsLocked`, `AcquiredSource`).
- `equipped_items` — Active equipment per player with unique `(PlayerId, Slot)` constraint and unique `PlayerInventoryItemId` reference.

## Redis Keyspace Design
- `player:state:{playerId}` — Serialized `PlayerRealTimeStateDto` with sliding TTL.
- `world:online` — Set of active online `playerId`s.
- `world:zone:{zoneId}` — Set of `playerId`s currently inside a 4K/5K/6K zone.
- `world:grid:{sessionId}:{cellX}:{cellZ}` — 100m x 100m spatial bucket set for fast nearby-player radius queries.
- `netcode:ticket:{ticketId}` — Single-use join ticket consumed atomically (`GETDEL`) by Unity Netcode server on `ConnectionApproval`.
- `server:kicks:{serverKey}` — FIFO kick list delivered to dedicated Unity servers on heartbeat.
- `auth:revoked:{jti}` & `auth:blocked:{accountId}` — Immediate JWT logout and moderation suspension/ban enforcement.
