using Mata.Application.Abstractions.Caching;
using Mata.Application.Abstractions.Persistence;
using Mata.Application.Common;
using Mata.Contracts.Common;
using Mata.Contracts.Profiles;
using Mata.Shared;
using Microsoft.EntityFrameworkCore;

namespace Mata.Application.Profiles;

public interface IProfileService
{
    Task<Result<PlayerProfileDto>> GetProfileAsync(Guid viewerPlayerId, Guid targetPlayerId, CancellationToken ct = default);
    Task<Result<PlayerProfileDto>> UpdateMyProfileAsync(Guid playerId, UpdatePlayerProfileRequest request, CancellationToken ct = default);
    Task<PagedResult<PlayerProfileDto>> SearchPlayersAsync(string? query, string? zoneId, int page, int pageSize, CancellationToken ct = default);
    Task<IReadOnlyList<LeaderboardEntryDto>> GetLeaderboardAsync(int top, CancellationToken ct = default);
}

public sealed class ProfileService(
    IMataDbContext db,
    IRealTimeStateStore stateStore,
    IClock clock) : IProfileService
{
    public async Task<Result<PlayerProfileDto>> GetProfileAsync(Guid viewerPlayerId, Guid targetPlayerId, CancellationToken ct = default)
    {
        if (viewerPlayerId != targetPlayerId)
        {
            var blocked = await db.PlayerBlocks.AsNoTracking().AnyAsync(b =>
                (b.BlockerId == targetPlayerId && b.BlockedId == viewerPlayerId) ||
                (b.BlockerId == viewerPlayerId && b.BlockedId == targetPlayerId), ct);

            if (blocked)
                return AppError.Forbidden("profile.blocked", "This player profile is unavailable.");
        }

        var profile = await db.PlayerProfiles
            .AsNoTracking()
            .Include(p => p.Account)
            .FirstOrDefaultAsync(p => p.Id == targetPlayerId, ct);

        if (profile is null)
            return AppError.NotFound("profile.not_found", "Player profile not found.");

        var state = await stateStore.GetPlayerStateAsync(targetPlayerId, ct);
        return DomainMappers.ToProfileDto(profile, state is not null, state?.ZoneId);
    }

    public async Task<Result<PlayerProfileDto>> UpdateMyProfileAsync(
        Guid playerId,
        UpdatePlayerProfileRequest request,
        CancellationToken ct = default)
    {
        var profile = await db.PlayerProfiles
            .Include(p => p.Account)
            .FirstOrDefaultAsync(p => p.Id == playerId, ct);

        if (profile is null)
            return AppError.NotFound("profile.not_found", "Player profile not found.");

        if (!string.IsNullOrWhiteSpace(request.DisplayName))
        {
            var trimmed = request.DisplayName.Trim();
            if (trimmed.Length < 2 || trimmed.Length > 32)
                return AppError.Validation("profile.invalid_display_name", "Display name must be between 2 and 32 characters.");
            profile.DisplayName = trimmed;
        }

        if (request.Bio is not null)
            profile.Bio = request.Bio.Trim().Length > 300 ? request.Bio.Trim()[..300] : request.Bio.Trim();

        if (!string.IsNullOrWhiteSpace(request.Department))
            profile.Department = request.Department.Trim();

        if (request.AcademicYear.HasValue)
            profile.AcademicYear = Math.Clamp(request.AcademicYear.Value, 1, 7);

        if (!string.IsNullOrWhiteSpace(request.HomeZoneId))
        {
            var exists = await db.WorldZones.AsNoTracking().AnyAsync(z => z.Id == request.HomeZoneId, ct);
            if (!exists)
                return AppError.Validation("profile.invalid_home_zone", $"Zone '{request.HomeZoneId}' does not exist.");
            profile.HomeZoneId = request.HomeZoneId;
        }

        if (!string.IsNullOrWhiteSpace(request.CurrentTitle))
            profile.CurrentTitle = request.CurrentTitle.Trim();

        if (request.Privacy is not null)
            profile.PrivacySettingsJson = DomainMappers.SerializePrivacy(request.Privacy);

        profile.UpdatedAt = clock.UtcNow;
        await db.SaveChangesAsync(ct);

        var state = await stateStore.GetPlayerStateAsync(playerId, ct);
        return DomainMappers.ToProfileDto(profile, state is not null, state?.ZoneId);
    }

    public async Task<PagedResult<PlayerProfileDto>> SearchPlayersAsync(
        string? query,
        string? zoneId,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var dbQuery = db.PlayerProfiles
            .AsNoTracking()
            .Include(p => p.Account)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query))
        {
            var q = query.Trim().ToLower();
            dbQuery = dbQuery.Where(p =>
                p.DisplayName.ToLower().Contains(q) ||
                p.Account.Username.ToLower().Contains(q) ||
                p.Department.ToLower().Contains(q));
        }

        if (!string.IsNullOrWhiteSpace(zoneId))
            dbQuery = dbQuery.Where(p => p.HomeZoneId == zoneId);

        var total = await dbQuery.CountAsync(ct);
        var profiles = await dbQuery
            .OrderByDescending(p => p.Level)
            .ThenBy(p => p.DisplayName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var states = await stateStore.GetPlayerStatesAsync(profiles.Select(p => p.Id), ct);

        return new PagedResult<PlayerProfileDto>
        {
            Items = profiles.Select(p =>
            {
                states.TryGetValue(p.Id, out var st);
                return DomainMappers.ToProfileDto(p, st is not null, st?.ZoneId);
            }).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }

    public async Task<IReadOnlyList<LeaderboardEntryDto>> GetLeaderboardAsync(int top, CancellationToken ct = default)
    {
        top = Math.Clamp(top, 1, 100);
        var rows = await db.PlayerProfiles
            .AsNoTracking()
            .Include(p => p.Account)
            .OrderByDescending(p => p.ExperiencePoints)
            .ThenByDescending(p => p.ReputationScore)
            .Take(top)
            .ToListAsync(ct);

        return rows.Select((p, idx) => new LeaderboardEntryDto
        {
            Rank = idx + 1,
            PlayerId = p.Id,
            DisplayName = p.DisplayName,
            Level = p.Level,
            ExperiencePoints = p.ExperiencePoints,
            ReputationScore = p.ReputationScore,
            CampusAffiliation = p.Account.CampusAffiliation
        }).ToList();
    }
}
