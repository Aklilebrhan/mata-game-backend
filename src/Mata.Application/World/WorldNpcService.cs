using System.Text.Json;
using Mata.Application.Abstractions.Caching;
using Mata.Application.Abstractions.Persistence;
using Mata.Application.Abstractions.Realtime;
using Mata.Application.Common;
using Mata.Application.Notifications;
using Mata.Contracts.Economy;
using Mata.Contracts.Notifications;
using Mata.Contracts.World;
using Mata.Contracts.WorldState;
using Mata.Domain.Entities.World;
using Mata.Shared;
using Microsoft.EntityFrameworkCore;

namespace Mata.Application.World;

public interface IWorldNpcService
{
    Task<IReadOnlyList<WorldZoneDto>> GetZonesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<WorldLandmarkDto>> GetLandmarksAsync(string? zoneId, CancellationToken ct = default);
    Task<IReadOnlyList<NpcDto>> GetNpcsAsync(string? zoneId, CancellationToken ct = default);
    Task<IReadOnlyList<QuestDto>> GetQuestsAsync(string? zoneId, CancellationToken ct = default);
    Task<IReadOnlyList<PlayerQuestDto>> GetPlayerQuestsAsync(Guid playerId, CancellationToken ct = default);
    Task<Result<NpcInteractionResponse>> InteractWithNpcAsync(Guid playerId, Guid npcId, NpcInteractionRequest request, CancellationToken ct = default);
}

public sealed class WorldNpcService(
    IMataDbContext db,
    IRealTimeStateStore stateStore,
    INotificationService notifications,
    IMataMetrics metrics,
    IClock clock) : IWorldNpcService
{
    private const long TransitFareCredits = 15;
    private static readonly TimeSpan CooldownWindow = TimeSpan.FromMinutes(2);

    public async Task<IReadOnlyList<WorldZoneDto>> GetZonesAsync(CancellationToken ct = default)
    {
        var zones = await db.WorldZones.AsNoTracking().OrderBy(z => z.DistrictArea).ThenBy(z => z.Name).ToListAsync(ct);
        var pops = await stateStore.GetZonePopulationsAsync(ct);

        return zones.Select(z => new WorldZoneDto
        {
            Id = z.Id,
            Name = z.Name,
            DistrictArea = z.DistrictArea,
            ZoneType = z.ZoneType,
            Description = z.Description,
            DefaultSpawnX = z.DefaultSpawnX,
            DefaultSpawnY = z.DefaultSpawnY,
            DefaultSpawnZ = z.DefaultSpawnZ,
            IsSafeZone = z.IsSafeZone,
            ActivePlayers = pops.TryGetValue(z.Id, out var count) ? count : 0
        }).ToList();
    }

    public async Task<IReadOnlyList<WorldLandmarkDto>> GetLandmarksAsync(string? zoneId, CancellationToken ct = default)
    {
        var query = db.WorldLandmarks.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(zoneId))
            query = query.Where(l => l.ZoneId == zoneId);

        var rows = await query.OrderBy(l => l.ZoneId).ThenBy(l => l.Name).ToListAsync(ct);
        return rows.Select(l => new WorldLandmarkDto
        {
            Id = l.Id,
            ZoneId = l.ZoneId,
            Code = l.Code,
            Name = l.Name,
            Category = l.Category,
            PosX = l.PosX,
            PosY = l.PosY,
            PosZ = l.PosZ,
            InteractionRadius = l.InteractionRadius,
            AvailableActions = ParseActions(l.AvailableActionsJson)
        }).ToList();
    }

    public async Task<IReadOnlyList<NpcDto>> GetNpcsAsync(string? zoneId, CancellationToken ct = default)
    {
        var query = db.NpcDefinitions.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(zoneId))
            query = query.Where(n => n.ZoneId == zoneId);

        var npcs = await query.OrderBy(n => n.ZoneId).ThenBy(n => n.Name).ToListAsync(ct);
        var addisHour = clock.UtcNow.ToOffset(TimeSpan.FromHours(3)).Hour;

        return npcs.Select(n => new NpcDto
        {
            Id = n.Id,
            Code = n.Code,
            Name = n.Name,
            Role = n.Role,
            ZoneId = n.ZoneId,
            PosX = n.DefaultPosX,
            PosY = n.DefaultPosY,
            PosZ = n.DefaultPosZ,
            GreetingLine = n.GreetingLine,
            CurrentScheduleActivity = ResolveScheduleActivity(n.Role, addisHour),
            PrefabKey = n.PrefabKey
        }).ToList();
    }

    public async Task<IReadOnlyList<QuestDto>> GetQuestsAsync(string? zoneId, CancellationToken ct = default)
    {
        var query = db.QuestDefinitions.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(zoneId))
            query = query.Where(q => q.ZoneId == zoneId);

        var rows = await query.OrderBy(q => q.RequiredLevel).ThenBy(q => q.Title).ToListAsync(ct);
        return rows.Select(q => new QuestDto
        {
            Id = q.Id,
            Code = q.Code,
            Title = q.Title,
            Description = q.Description,
            ZoneId = q.ZoneId,
            GiverNpcId = q.GiverNpcId,
            RewardCredits = q.RewardCredits,
            RewardXp = q.RewardXp,
            RewardReputation = q.RewardReputation,
            RequiredLevel = q.RequiredLevel,
            IsRepeatable = q.IsRepeatable
        }).ToList();
    }

    public async Task<IReadOnlyList<PlayerQuestDto>> GetPlayerQuestsAsync(Guid playerId, CancellationToken ct = default)
    {
        var rows = await db.PlayerQuests
            .AsNoTracking()
            .Include(pq => pq.Quest)
            .Where(pq => pq.PlayerId == playerId)
            .OrderByDescending(pq => pq.AcceptedAt)
            .ToListAsync(ct);

        return rows.Select(pq => new PlayerQuestDto
        {
            PlayerQuestId = pq.Id,
            QuestId = pq.QuestId,
            Code = pq.Quest.Code,
            Title = pq.Quest.Title,
            Status = pq.Status,
            Progress = pq.Progress,
            TargetCount = pq.Quest.TargetCount,
            AcceptedAt = pq.AcceptedAt,
            CompletedAt = pq.CompletedAt
        }).ToList();
    }

    public async Task<Result<NpcInteractionResponse>> InteractWithNpcAsync(
        Guid playerId,
        Guid npcId,
        NpcInteractionRequest request,
        CancellationToken ct = default)
    {
        var npc = await db.NpcDefinitions.FirstOrDefaultAsync(n => n.Id == npcId, ct);
        if (npc is null)
            return AppError.NotFound("world.npc_not_found", "NPC not found.");

        var player = await db.PlayerProfiles.FirstOrDefaultAsync(p => p.Id == playerId, ct);
        if (player is null)
            return AppError.NotFound("world.player_not_found", "Player not found.");

        // Server-side proximity validation
        var dx = request.PlayerPosX - npc.DefaultPosX;
        var dz = request.PlayerPosZ - npc.DefaultPosZ;
        var dist = MathF.Sqrt(dx * dx + dz * dz);
        if (dist > 30f)
            return AppError.Validation("world.too_far", $"Move closer to {npc.Name} before interacting (distance {dist:F1}m > 30m).");

        var now = clock.UtcNow;
        var response = new NpcInteractionResponse
        {
            NpcId = npc.Id,
            NpcName = npc.Name,
            Action = request.Action,
            DialogueText = npc.GreetingLine
        };

        switch (request.Action)
        {
            case NpcInteractionAction.Talk:
                break;

            case NpcInteractionAction.BrowseShop:
                response.DialogueText = $"{npc.Name}: Take a look at what we have in stock today at {npc.ZoneId}.";
                break;

            case NpcInteractionAction.AcceptQuest:
            {
                var quest = request.QuestId.HasValue
                    ? await db.QuestDefinitions.FirstOrDefaultAsync(q => q.Id == request.QuestId.Value, ct)
                    : await db.QuestDefinitions.FirstOrDefaultAsync(q => q.GiverNpcId == npc.Id, ct);

                if (quest is null)
                    return AppError.NotFound("world.quest_not_found", "No quest available from this NPC.");

                if (player.Level < quest.RequiredLevel)
                    return AppError.Forbidden("world.quest_level_required", $"Requires level {quest.RequiredLevel}.");

                var existing = await db.PlayerQuests
                    .FirstOrDefaultAsync(pq => pq.PlayerId == playerId && pq.QuestId == quest.Id && pq.Status == QuestStatus.Active, ct);
                if (existing is not null)
                    return AppError.Conflict("world.quest_already_active", "You already have this quest active.");

                if (!quest.IsRepeatable && await db.PlayerQuests.AnyAsync(pq => pq.PlayerId == playerId && pq.QuestId == quest.Id && pq.Status == QuestStatus.Completed, ct))
                    return AppError.Conflict("world.quest_already_completed", "You have already completed this quest.");

                var pq = new PlayerQuest
                {
                    PlayerId = playerId,
                    QuestId = quest.Id,
                    Status = QuestStatus.Active,
                    Progress = 0,
                    AcceptedAt = now
                };
                db.PlayerQuests.Add(pq);
                response.DialogueText = $"Quest accepted: {quest.Title}. {quest.Description}";
                response.UpdatedQuest = new PlayerQuestDto
                {
                    PlayerQuestId = pq.Id,
                    QuestId = quest.Id,
                    Code = quest.Code,
                    Title = quest.Title,
                    Status = pq.Status,
                    Progress = pq.Progress,
                    TargetCount = quest.TargetCount,
                    AcceptedAt = pq.AcceptedAt
                };
                break;
            }

            case NpcInteractionAction.CompleteQuest:
            {
                var activeQuest = await db.PlayerQuests
                    .Include(pq => pq.Quest)
                    .FirstOrDefaultAsync(pq =>
                        pq.PlayerId == playerId &&
                        pq.Status == QuestStatus.Active &&
                        (!request.QuestId.HasValue || pq.QuestId == request.QuestId.Value), ct);

                if (activeQuest is null)
                    return AppError.NotFound("world.active_quest_not_found", "No matching active quest to complete.");

                activeQuest.Progress = activeQuest.Quest.TargetCount;
                activeQuest.Status = QuestStatus.Completed;
                activeQuest.CompletedAt = now;

                if (activeQuest.Quest.RewardCredits > 0)
                {
                    var tx = await WalletLedgerHelper.ApplyCreditDeltaAsync(
                        db, playerId, CurrencyType.Credits, activeQuest.Quest.RewardCredits,
                        TransactionType.QuestReward, $"Quest reward: {activeQuest.Quest.Title}", now,
                        referenceId: activeQuest.QuestId.ToString(), ct: ct);
                    if (tx.IsFailure) return tx.Error!;
                    response.CreditsDelta = activeQuest.Quest.RewardCredits;
                }

                player.AddExperience(activeQuest.Quest.RewardXp);
                player.ReputationScore += activeQuest.Quest.RewardReputation;
                player.QuestsCompleted++;
                player.UpdatedAt = now;

                response.ExperienceAwarded = activeQuest.Quest.RewardXp;
                response.ReputationDelta = activeQuest.Quest.RewardReputation;
                response.DialogueText = $"Great work! Completed '{activeQuest.Quest.Title}'. Earned {activeQuest.Quest.RewardCredits} Credits and {activeQuest.Quest.RewardXp} XP.";
                response.UpdatedQuest = new PlayerQuestDto
                {
                    PlayerQuestId = activeQuest.Id,
                    QuestId = activeQuest.QuestId,
                    Code = activeQuest.Quest.Code,
                    Title = activeQuest.Quest.Title,
                    Status = activeQuest.Status,
                    Progress = activeQuest.Progress,
                    TargetCount = activeQuest.Quest.TargetCount,
                    AcceptedAt = activeQuest.AcceptedAt,
                    CompletedAt = activeQuest.CompletedAt
                };

                await notifications.DispatchAsync(
                    playerId,
                    NotificationType.QuestCompleted,
                    "Campus Quest Completed",
                    $"You completed '{activeQuest.Quest.Title}' (+{activeQuest.Quest.RewardCredits} Credits, +{activeQuest.Quest.RewardXp} XP).",
                    ct: ct);
                break;
            }

            case NpcInteractionAction.WorkShift:
            {
                if (npc.WorkShiftWageCredits <= 0)
                    return AppError.Validation("world.no_gig_available", $"{npc.Name} does not offer part-time campus shifts.");

                var recentWork = await db.WorldInteractionLogs.AsNoTracking()
                    .Where(l => l.PlayerId == playerId && l.NpcId == npc.Id && l.Action == NpcInteractionAction.WorkShift)
                    .OrderByDescending(l => l.OccurredAt)
                    .FirstOrDefaultAsync(ct);

                if (recentWork is not null && now - recentWork.OccurredAt < CooldownWindow)
                    return AppError.RateLimited("world.work_cooldown", "Take a short breather before starting another campus shift.");

                var tx = await WalletLedgerHelper.ApplyCreditDeltaAsync(
                    db, playerId, CurrencyType.Credits, npc.WorkShiftWageCredits,
                    TransactionType.GigWage, $"Campus gig shift with {npc.Name} at {npc.ZoneId}", now,
                    referenceId: npc.Code, ct: ct);
                if (tx.IsFailure) return tx.Error!;

                player.AddExperience(npc.WorkShiftXp);
                player.ReputationScore += 3;
                player.GigsCompleted++;
                player.UpdatedAt = now;

                response.CreditsDelta = npc.WorkShiftWageCredits;
                response.ExperienceAwarded = npc.WorkShiftXp;
                response.ReputationDelta = 3;
                response.DialogueText = $"{npc.Name}: Thanks for the help! Here is your {npc.WorkShiftWageCredits} Credits shift pay.";
                break;
            }

            case NpcInteractionAction.StudySession:
            {
                if (npc.Role is not (NpcRole.Professor or NpcRole.Librarian))
                    return AppError.Validation("world.not_academic_npc", "Find a professor or librarian at 4 Kilo, 5 Kilo, or Kennedy Library to study.");

                var recentStudy = await db.WorldInteractionLogs.AsNoTracking()
                    .Where(l => l.PlayerId == playerId && l.Action == NpcInteractionAction.StudySession)
                    .OrderByDescending(l => l.OccurredAt)
                    .FirstOrDefaultAsync(ct);

                if (recentStudy is not null && now - recentStudy.OccurredAt < CooldownWindow)
                    return AppError.RateLimited("world.study_cooldown", "Study cooldown active; grab a buna or walk between campuses first.");

                const long studyXp = 120;
                player.AddExperience(studyXp);
                player.ReputationScore += 5;
                player.UpdatedAt = now;

                response.ExperienceAwarded = studyXp;
                response.ReputationDelta = 5;
                response.DialogueText = $"{npc.Name}: Productive study session! Your academic standing and XP increased.";
                break;
            }

            case NpcInteractionAction.RideTransit:
            {
                if (npc.Role != NpcRole.TransitDriver)
                    return AppError.Validation("world.not_transit_driver", "Speak to a Bajaj or minibus driver to travel between 4 Kilo, 5 Kilo, and 6 Kilo.");

                if (string.IsNullOrWhiteSpace(request.TargetZoneId))
                    return AppError.Validation("world.target_zone_required", "Specify targetZoneId for campus transit.");

                var destZone = await db.WorldZones.AsNoTracking().FirstOrDefaultAsync(z => z.Id == request.TargetZoneId, ct);
                if (destZone is null)
                    return AppError.NotFound("world.zone_not_found", $"Destination zone '{request.TargetZoneId}' not found.");

                var tx = await WalletLedgerHelper.ApplyCreditDeltaAsync(
                    db, playerId, CurrencyType.Credits, -TransitFareCredits,
                    TransactionType.TransitFare, $"Bajaj/minibus ride from {npc.ZoneId} to {destZone.Id}", now,
                    referenceId: destZone.Id, ct: ct);
                if (tx.IsFailure) return tx.Error!;

                var state = await stateStore.GetPlayerStateAsync(playerId, ct);
                if (state is not null)
                {
                    state.ZoneId = destZone.Id;
                    state.X = destZone.DefaultSpawnX;
                    state.Y = destZone.DefaultSpawnY;
                    state.Z = destZone.DefaultSpawnZ;
                    state.MovementState = MovementState.RidingTransit;
                    state.UpdatedAt = now;
                    await stateStore.SetPlayerStateAsync(state, TimeSpan.FromMinutes(3), ct);
                }

                response.CreditsDelta = -TransitFareCredits;
                response.TeleportedToZoneId = destZone.Id;
                response.TeleportedX = destZone.DefaultSpawnX;
                response.TeleportedY = destZone.DefaultSpawnY;
                response.TeleportedZ = destZone.DefaultSpawnZ;
                response.DialogueText = $"{npc.Name}: Hop in! Dropping you at {destZone.Name} ({TransitFareCredits} Credits).";
                break;
            }
        }

        db.WorldInteractionLogs.Add(new WorldInteractionLog
        {
            PlayerId = playerId,
            NpcId = npc.Id,
            ZoneId = npc.ZoneId,
            Action = request.Action,
            CreditsDelta = response.CreditsDelta,
            XpAwarded = response.ExperienceAwarded,
            Details = response.DialogueText,
            OccurredAt = now
        });

        await db.SaveChangesAsync(ct);
        metrics.RecordNpcInteraction(request.Action.ToString());
        return response;
    }

    private static string ResolveScheduleActivity(NpcRole role, int addisHour) => (role, addisHour) switch
    {
        (NpcRole.Professor, >= 8 and < 12) => "Morning Lecture",
        (NpcRole.Professor, >= 12 and < 14) => "Lunch Break at Faculty Lounge",
        (NpcRole.Professor, >= 14 and < 18) => "Office Hours & Lab Supervision",
        (NpcRole.Barista, >= 7 and < 11) => "Morning Buna & Macchiato Rush",
        (NpcRole.Barista, >= 14 and < 20) => "Afternoon Coffee Service",
        (NpcRole.TransitDriver, >= 6 and < 22) => "Running 4 Kilo - 5 Kilo - 6 Kilo Route",
        (NpcRole.Librarian, >= 8 and < 22) => "Assisting Students at Study Hall",
        (NpcRole.CampusGuard, _) => "Patrolling Campus Gate",
        _ => "Open for Student Interactions"
    };

    private static List<string> ParseActions(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<List<string>>(json) ?? [];
        }
        catch
        {
            return [];
        }
    }
}
