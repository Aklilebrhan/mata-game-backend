using Mata.Application.Abstractions.Caching;
using Mata.Application.Abstractions.Persistence;
using Mata.Application.Abstractions.Realtime;
using Mata.Application.Abstractions.Security;
using Mata.Application.Common;
using Mata.Contracts.Accounts;
using Mata.Contracts.Avatars;
using Mata.Contracts.Economy;
using Mata.Domain.Entities.Accounts;
using Mata.Domain.Entities.Avatars;
using Mata.Domain.Entities.Economy;
using Mata.Domain.Entities.Moderation;
using Mata.Domain.Entities.Notifications;
using Mata.Domain.Entities.Profiles;
using Mata.Shared;
using Microsoft.EntityFrameworkCore;

namespace Mata.Application.Accounts;

public interface IAccountService
{
    Task<Result<AuthResponse>> RegisterAsync(RegisterAccountRequest request, string? ipAddress, string? userAgent, bool includeDevCode, CancellationToken ct = default);
    Task<Result<AuthResponse>> LoginAsync(LoginRequest request, string? ipAddress, string? userAgent, CancellationToken ct = default);
    Task<Result<AuthResponse>> RefreshAsync(RefreshTokenRequest request, string? ipAddress, CancellationToken ct = default);
    Task<Result> LogoutAsync(Guid accountId, string? refreshToken, string? currentJti, CancellationToken ct = default);
    Task<Result> ChangePasswordAsync(Guid accountId, ChangePasswordRequest request, CancellationToken ct = default);
    Task<Result<AccountDto>> GetMyAccountAsync(Guid accountId, CancellationToken ct = default);
    Task<Result<UniversityVerificationChallengeResponse>> RequestUniversityVerificationAsync(Guid accountId, RequestUniversityVerificationRequest request, bool includeDevCode, CancellationToken ct = default);
    Task<Result<AccountDto>> ConfirmUniversityVerificationAsync(Guid accountId, ConfirmUniversityVerificationRequest request, CancellationToken ct = default);
    Task<Result> RequestAccountDeletionAsync(Guid accountId, CancellationToken ct = default);
}

public sealed class AccountService(
    IMataDbContext db,
    IPasswordHashService passwordHasher,
    ITokenService tokenService,
    IRealTimeStateStore stateStore,
    IMataMetrics metrics,
    IClock clock) : IAccountService
{
    private const long StarterCampusCredits = 1000;
    private const long StarterCampusTokens = 25;

    public async Task<Result<AuthResponse>> RegisterAsync(
        RegisterAccountRequest request,
        string? ipAddress,
        string? userAgent,
        bool includeDevCode,
        CancellationToken ct = default)
    {
        var username = (request.Username ?? string.Empty).Trim();
        var email = (request.Email ?? string.Empty).Trim();
        var password = request.Password ?? string.Empty;

        if (username.Length < 3 || username.Length > 24 || !username.All(c => char.IsLetterOrDigit(c) || c is '_' or '.'))
            return AppError.Validation("account.invalid_username", "Username must be 3-24 characters using letters, digits, '.' or '_'.");

        if (!email.Contains('@') || !email.Contains('.'))
            return AppError.Validation("account.invalid_email", "A valid email address is required.");

        if (password.Length < 8)
            return AppError.Validation("account.weak_password", "Password must be at least 8 characters.");

        var normUser = username.ToUpperInvariant();
        var normEmail = email.ToUpperInvariant();

        if (await db.Accounts.AnyAsync(a => a.NormalizedUsername == normUser, ct))
            return AppError.Conflict("account.username_taken", "Username is already taken.");

        if (await db.Accounts.AnyAsync(a => a.NormalizedEmail == normEmail, ct))
            return AppError.Conflict("account.email_taken", "Email is already registered.");

        var now = clock.UtcNow;
        var homeZoneId = request.CampusAffiliation switch
        {
            CampusAffiliation.FiveKilo => CampusWorldConstants.Zones.FiveKiloAait,
            CampusAffiliation.SixKilo => CampusWorldConstants.Zones.SixKiloMain,
            _ => CampusWorldConstants.Zones.FourKiloCncs
        };

        var zone = await db.WorldZones.AsNoTracking().FirstOrDefaultAsync(z => z.Id == homeZoneId, ct);

        var account = new Account
        {
            Username = username,
            NormalizedUsername = normUser,
            Email = email,
            NormalizedEmail = normEmail,
            PasswordHash = passwordHasher.HashPassword(password),
            Role = AccountRole.Player,
            Status = AccountStatus.Active,
            CampusAffiliation = request.CampusAffiliation,
            CreatedAt = now,
            UpdatedAt = now,
            LastLoginAt = now
        };

        var profile = new PlayerProfile
        {
            AccountId = account.Id,
            DisplayName = string.IsNullOrWhiteSpace(request.DisplayName) ? username : request.DisplayName.Trim(),
            Department = string.IsNullOrWhiteSpace(request.Department) ? "General Studies" : request.Department.Trim(),
            HomeZoneId = homeZoneId,
            CreatedAt = now,
            UpdatedAt = now
        };

        var checkpoint = new PlayerStateCheckpoint
        {
            PlayerId = profile.Id,
            LastZoneId = homeZoneId,
            PosX = zone?.DefaultSpawnX ?? 0f,
            PosY = zone?.DefaultSpawnY ?? 0f,
            PosZ = zone?.DefaultSpawnZ ?? 0f,
            SavedAt = now
        };

        var avatar = new AvatarCustomization
        {
            PlayerId = profile.Id,
            UpdatedAt = now
        };

        var wallet = new PlayerWallet
        {
            PlayerId = profile.Id,
            CreditsBalance = StarterCampusCredits,
            TokensBalance = StarterCampusTokens,
            DailyEarnedCredits = 0,
            DailyResetAt = now.Date.AddDays(1),
            UpdatedAt = now
        };

        var starterTx = new WalletTransaction
        {
            WalletId = wallet.Id,
            PlayerId = profile.Id,
            CurrencyType = CurrencyType.Credits,
            Amount = StarterCampusCredits,
            BalanceAfter = StarterCampusCredits,
            TransactionType = TransactionType.StarterGrant,
            Description = "Welcome to Mata 4 Kilo - 6 Kilo Campus! Starter allowance.",
            CreatedAt = now
        };

        var notifPrefs = new NotificationPreference
        {
            PlayerId = profile.Id,
            UpdatedAt = now
        };

        db.Accounts.Add(account);
        db.PlayerProfiles.Add(profile);
        db.PlayerStateCheckpoints.Add(checkpoint);
        db.AvatarCustomizations.Add(avatar);
        db.PlayerWallets.Add(wallet);
        db.WalletTransactions.Add(starterTx);
        db.NotificationPreferences.Add(notifPrefs);

        // Grant starter clothing items & auto-equip one per slot
        var starterClothes = await db.ClothingItems.Where(c => c.IsStarterItem).ToListAsync(ct);
        var equippedSlots = new HashSet<EquipmentSlot>();
        foreach (var item in starterClothes)
        {
            var inv = new PlayerInventoryItem
            {
                PlayerId = profile.Id,
                ItemKind = InventoryItemKind.Clothing,
                ClothingItemId = item.Id,
                Quantity = 1,
                CustomColorHex = item.DefaultColorHex,
                AcquiredSource = "Starter",
                AcquiredAt = now
            };
            db.PlayerInventoryItems.Add(inv);

            if (equippedSlots.Add(item.Slot))
            {
                db.EquippedItems.Add(new EquippedItem
                {
                    PlayerId = profile.Id,
                    Slot = item.Slot,
                    PlayerInventoryItemId = inv.Id,
                    ClothingItemId = item.Id,
                    EquippedColorHex = item.DefaultColorHex,
                    EquippedAt = now
                });
            }
        }

        var rawRefresh = tokenService.GenerateRefreshToken();
        db.RefreshTokens.Add(new RefreshToken
        {
            AccountId = account.Id,
            TokenHash = SecurityHelpers.Sha256Hex(rawRefresh),
            DeviceInfo = "Registration",
            IpAddress = ipAddress,
            ExpiresAt = now.AddDays(30),
            CreatedAt = now
        });

        db.SecurityAuditLogs.Add(new SecurityAuditLog
        {
            AccountId = account.Id,
            EventType = "AccountRegistered",
            Severity = "Info",
            IpAddress = ipAddress,
            UserAgent = userAgent,
            CreatedAt = now
        });

        await db.SaveChangesAsync(ct);

        var jwt = tokenService.GenerateAccessToken(account.Id, profile.Id, account.Username, account.Role);
        metrics.RecordLogin(true);
        return BuildAuthResponse(account, profile.Id, jwt, rawRefresh);
    }

    public async Task<Result<AuthResponse>> LoginAsync(
        LoginRequest request,
        string? ipAddress,
        string? userAgent,
        CancellationToken ct = default)
    {
        var norm = (request.Identifier ?? string.Empty).Trim().ToUpperInvariant();
        var providedPassword = request.Password ?? string.Empty;
        if (string.IsNullOrEmpty(norm) || string.IsNullOrEmpty(providedPassword))
            return AppError.Unauthorized("account.invalid_credentials", "Invalid username/email or password.");

        var account = await db.Accounts
            .Include(a => a.Profile)
            .FirstOrDefaultAsync(a => a.NormalizedUsername == norm || a.NormalizedEmail == norm, ct);

        var now = clock.UtcNow;
        if (account is null || !passwordHasher.VerifyPassword(account.PasswordHash, providedPassword))
        {
            db.SecurityAuditLogs.Add(new SecurityAuditLog
            {
                AccountId = account?.Id,
                EventType = "LoginFailed",
                Severity = "Warning",
                IpAddress = ipAddress,
                UserAgent = userAgent,
                DetailsJson = $"{{\"identifier\":\"{(request.Identifier ?? string.Empty).Replace("\"", "")}\"}}",
                CreatedAt = now
            });
            await db.SaveChangesAsync(ct);
            metrics.RecordLogin(false);
            return AppError.Unauthorized("account.invalid_credentials", "Invalid username/email or password.");
        }

        var statusCheck = EnsureAccountCanAuthenticate(account, now);
        if (statusCheck.IsFailure)
            return statusCheck.Error!;

        account.LastLoginAt = now;
        account.UpdatedAt = now;

        var rawRefresh = tokenService.GenerateRefreshToken();
        db.RefreshTokens.Add(new RefreshToken
        {
            AccountId = account.Id,
            TokenHash = SecurityHelpers.Sha256Hex(rawRefresh),
            DeviceInfo = request.DeviceInfo,
            IpAddress = ipAddress,
            ExpiresAt = now.AddDays(30),
            CreatedAt = now
        });

        db.SecurityAuditLogs.Add(new SecurityAuditLog
        {
            AccountId = account.Id,
            EventType = "LoginSuccess",
            Severity = "Info",
            IpAddress = ipAddress,
            UserAgent = userAgent,
            CreatedAt = now
        });

        await db.SaveChangesAsync(ct);

        var playerId = account.Profile!.Id;
        var jwt = tokenService.GenerateAccessToken(account.Id, playerId, account.Username, account.Role);
        metrics.RecordLogin(true);
        return BuildAuthResponse(account, playerId, jwt, rawRefresh);
    }

    public async Task<Result<AuthResponse>> RefreshAsync(
        RefreshTokenRequest request,
        string? ipAddress,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            return AppError.Unauthorized("account.invalid_refresh_token", "Refresh token is required.");

        var hash = SecurityHelpers.Sha256Hex(request.RefreshToken);
        var token = await db.RefreshTokens
            .Include(t => t.Account)
            .ThenInclude(a => a.Profile)
            .FirstOrDefaultAsync(t => t.TokenHash == hash, ct);

        var now = clock.UtcNow;
        if (token is null || !token.IsActive(now))
            return AppError.Unauthorized("account.invalid_refresh_token", "Refresh token is invalid or expired.");

        var statusCheck = EnsureAccountCanAuthenticate(token.Account, now);
        if (statusCheck.IsFailure)
            return statusCheck.Error!;

        var newRawRefresh = tokenService.GenerateRefreshToken();
        var newHash = SecurityHelpers.Sha256Hex(newRawRefresh);

        token.RevokedAt = now;
        token.ReplacedByTokenHash = newHash;

        db.RefreshTokens.Add(new RefreshToken
        {
            AccountId = token.AccountId,
            TokenHash = newHash,
            DeviceInfo = request.DeviceInfo,
            IpAddress = ipAddress,
            ExpiresAt = now.AddDays(30),
            CreatedAt = now
        });

        await db.SaveChangesAsync(ct);

        var playerId = token.Account.Profile!.Id;
        var jwt = tokenService.GenerateAccessToken(token.AccountId, playerId, token.Account.Username, token.Account.Role);
        return BuildAuthResponse(token.Account, playerId, jwt, newRawRefresh);
    }

    public async Task<Result> LogoutAsync(
        Guid accountId,
        string? refreshToken,
        string? currentJti,
        CancellationToken ct = default)
    {
        var now = clock.UtcNow;
        if (!string.IsNullOrWhiteSpace(refreshToken))
        {
            var hash = SecurityHelpers.Sha256Hex(refreshToken);
            var token = await db.RefreshTokens.FirstOrDefaultAsync(t => t.AccountId == accountId && t.TokenHash == hash, ct);
            if (token is not null && token.RevokedAt is null)
                token.RevokedAt = now;
        }

        if (!string.IsNullOrWhiteSpace(currentJti))
            await stateStore.RevokeTokenJtiAsync(currentJti, TimeSpan.FromHours(2), ct);

        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Result> ChangePasswordAsync(Guid accountId, ChangePasswordRequest request, CancellationToken ct = default)
    {
        var newPassword = request.NewPassword ?? string.Empty;
        var currentPassword = request.CurrentPassword ?? string.Empty;
        if (newPassword.Length < 8)
            return Result.Failure(AppError.Validation("account.weak_password", "New password must be at least 8 characters."));

        var account = await db.Accounts.FirstOrDefaultAsync(a => a.Id == accountId, ct);
        if (account is null)
            return Result.Failure(AppError.NotFound("account.not_found", "Account not found."));

        if (!passwordHasher.VerifyPassword(account.PasswordHash, currentPassword))
            return Result.Failure(AppError.Unauthorized("account.invalid_password", "Current password is incorrect."));

        var now = clock.UtcNow;
        account.PasswordHash = passwordHasher.HashPassword(newPassword);
        account.UpdatedAt = now;

        // Revoke all active refresh tokens on password change
        var activeTokens = await db.RefreshTokens
            .Where(t => t.AccountId == accountId && t.RevokedAt == null)
            .ToListAsync(ct);
        foreach (var t in activeTokens)
            t.RevokedAt = now;

        db.SecurityAuditLogs.Add(new SecurityAuditLog
        {
            AccountId = accountId,
            EventType = "PasswordChanged",
            Severity = "Info",
            CreatedAt = now
        });

        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Result<AccountDto>> GetMyAccountAsync(Guid accountId, CancellationToken ct = default)
    {
        var account = await db.Accounts
            .AsNoTracking()
            .Include(a => a.Profile)
            .FirstOrDefaultAsync(a => a.Id == accountId, ct);

        if (account is null || account.Profile is null)
            return AppError.NotFound("account.not_found", "Account not found.");

        return ToAccountDto(account, account.Profile.Id);
    }

    public async Task<Result<UniversityVerificationChallengeResponse>> RequestUniversityVerificationAsync(
        Guid accountId,
        RequestUniversityVerificationRequest request,
        bool includeDevCode,
        CancellationToken ct = default)
    {
        var uniEmail = (request.UniversityEmail ?? string.Empty).Trim().ToLowerInvariant();
        if (!uniEmail.Contains('@') || !(uniEmail.EndsWith(".edu.et") || uniEmail.EndsWith(".edu") || uniEmail.Contains("aau")))
            return AppError.Validation("account.invalid_university_email", "Please provide a valid university email (e.g., name@aau.edu.et).");

        if (string.IsNullOrWhiteSpace(request.StudentIdNumber))
            return AppError.Validation("account.invalid_student_id", "Student ID number is required.");

        var account = await db.Accounts.FirstOrDefaultAsync(a => a.Id == accountId, ct);
        if (account is null)
            return AppError.NotFound("account.not_found", "Account not found.");

        var now = clock.UtcNow;
        var code = SecurityHelpers.GenerateNumericCode(6);
        var expiresAt = now.AddMinutes(15);

        db.UniversityVerificationRequests.Add(new UniversityVerificationRequest
        {
            AccountId = accountId,
            UniversityEmail = uniEmail,
            StudentIdNumber = request.StudentIdNumber.Trim(),
            VerificationCodeHash = SecurityHelpers.Sha256Hex(code),
            CreatedAt = now,
            ExpiresAt = expiresAt
        });

        await db.SaveChangesAsync(ct);

        var parts = uniEmail.Split('@');
        var masked = parts[0].Length <= 2
            ? $"**@{parts[1]}"
            : $"{parts[0][..2]}***@{parts[1]}";

        return new UniversityVerificationChallengeResponse
        {
            Status = "PendingVerification",
            MaskedUniversityEmail = masked,
            ExpiresAt = expiresAt,
            DevVerificationCode = includeDevCode ? code : null
        };
    }

    public async Task<Result<AccountDto>> ConfirmUniversityVerificationAsync(
        Guid accountId,
        ConfirmUniversityVerificationRequest request,
        CancellationToken ct = default)
    {
        var now = clock.UtcNow;
        var code = (request.VerificationCode ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(code))
            return AppError.Validation("account.invalid_verification_code", "Verification code is invalid or expired.");

        var codeHash = SecurityHelpers.Sha256Hex(code);

        var latest = await db.UniversityVerificationRequests
            .Where(r => r.AccountId == accountId && !r.IsVerified && r.ExpiresAt > now)
            .OrderByDescending(r => r.CreatedAt)
            .FirstOrDefaultAsync(ct);

        if (latest is null || latest.VerificationCodeHash != codeHash)
            return AppError.Validation("account.invalid_verification_code", "Verification code is invalid or expired.");

        var account = await db.Accounts.Include(a => a.Profile).FirstOrDefaultAsync(a => a.Id == accountId, ct);
        if (account is null || account.Profile is null)
            return AppError.NotFound("account.not_found", "Account not found.");

        latest.IsVerified = true;
        latest.VerifiedAt = now;

        account.UniversityVerified = true;
        account.UniversityEmail = latest.UniversityEmail;
        account.StudentIdNumber = latest.StudentIdNumber;
        account.UpdatedAt = now;

        // Reward verified university students with bonus XP + reputation
        account.Profile.AddExperience(150);
        account.Profile.ReputationScore += 25;
        account.Profile.UpdatedAt = now;

        await db.SaveChangesAsync(ct);
        return ToAccountDto(account, account.Profile.Id);
    }

    public async Task<Result> RequestAccountDeletionAsync(Guid accountId, CancellationToken ct = default)
    {
        var account = await db.Accounts.FirstOrDefaultAsync(a => a.Id == accountId, ct);
        if (account is null)
            return Result.Failure(AppError.NotFound("account.not_found", "Account not found."));

        var now = clock.UtcNow;
        account.Status = AccountStatus.PendingDeletion;
        account.UpdatedAt = now;

        var activeTokens = await db.RefreshTokens.Where(t => t.AccountId == accountId && t.RevokedAt == null).ToListAsync(ct);
        foreach (var t in activeTokens)
            t.RevokedAt = now;

        await stateStore.SetAccountBlockedAsync(accountId, now.AddYears(10), ct);
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    private Result EnsureAccountCanAuthenticate(Account account, DateTimeOffset now)
    {
        if (account.Status == AccountStatus.Banned)
            return Result.Failure(AppError.Forbidden("account.banned", "This account has been permanently banned."));

        if (account.Status == AccountStatus.PendingDeletion)
            return Result.Failure(AppError.Forbidden("account.pending_deletion", "This account is scheduled for deletion."));

        if (account.Status == AccountStatus.Suspended)
        {
            if (account.SuspendedUntil.HasValue && account.SuspendedUntil.Value <= now)
            {
                account.Status = AccountStatus.Active;
                account.SuspendedUntil = null;
            }
            else
            {
                return Result.Failure(AppError.Forbidden("account.suspended", $"Account is suspended until {account.SuspendedUntil:O}."));
            }
        }

        return Result.Success();
    }

    private static AuthResponse BuildAuthResponse(Account account, Guid playerId, GeneratedAccessToken jwt, string rawRefresh) => new()
    {
        AccessToken = jwt.Token,
        RefreshToken = rawRefresh,
        AccessTokenExpiresAt = jwt.ExpiresAt,
        Account = ToAccountDto(account, playerId)
    };

    private static AccountDto ToAccountDto(Account account, Guid playerId) => new()
    {
        AccountId = account.Id,
        PlayerId = playerId,
        Username = account.Username,
        Email = account.Email,
        Role = account.Role,
        Status = account.Status,
        UniversityVerified = account.UniversityVerified,
        UniversityEmail = account.UniversityEmail,
        StudentIdNumber = account.StudentIdNumber,
        CampusAffiliation = account.CampusAffiliation,
        CreatedAt = account.CreatedAt,
        LastLoginAt = account.LastLoginAt
    };
}
