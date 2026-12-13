using System.Globalization;
using Erp.Application.Security;
using Erp.Contracts.Security;
using Erp.Domain.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Erp.Infrastructure.Security;

/// <summary>
/// Login, refresh rotation and password changes. Refresh tokens are opaque values; only their
/// SHA-256 hash is stored. A reused refresh token revokes its whole family and is audited.
/// </summary>
public sealed class AuthService(
    SecurityDbContext db,
    UserManager<ApplicationUser> users,
    ISecuritySettings settings,
    IPermissionService permissions,
    JwtTokenService jwt,
    TimeProvider clock) : IAuthService
{
    private const string Success = "success";
    private const string InvalidCredentials = "invalid_credentials";
    private const string Inactive = "inactive";
    private const string LockedOut = "locked_out";
    private const string RefreshReuse = "refresh_reuse";
    private const string RefreshExpired = "refresh_expired";
    private const string RefreshInvalid = "refresh_invalid";

    public async Task<LoginResult> LoginAsync(LoginRequest request, RequestContext context, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);
        var now = clock.GetUtcNow();
        var userName = request.UserName?.Trim() ?? "";
        var user = userName.Length == 0 || string.IsNullOrEmpty(request.Password)
            ? null
            : await users.FindByNameAsync(userName);
        if (user is null)
        {
            Audit(userName, null, false, InvalidCredentials, context, now);
            await db.SaveChangesAsync(ct);
            return new LoginResult(LoginStatus.InvalidCredentials, null, null);
        }

        if (!user.IsActive)
        {
            Audit(user.UserName ?? userName, user.Id, false, Inactive, context, now);
            await db.SaveChangesAsync(ct);
            return new LoginResult(LoginStatus.Inactive, null, null);
        }

        if (user.LockoutEnd is { } lockoutEnd && lockoutEnd > now)
        {
            Audit(user.UserName ?? userName, user.Id, false, LockedOut, context, now);
            await db.SaveChangesAsync(ct);
            return new LoginResult(LoginStatus.LockedOut, null, lockoutEnd);
        }

        if (user.LockoutEnd is not null)
        {
            user.LockoutEnd = null;
            user.AccessFailedCount = 0;
        }

        if (!await users.CheckPasswordAsync(user, request.Password))
        {
            var attempts = await SettingAsync("LockoutAttempts", ct);
            var minutes = await SettingAsync("LockoutMinutes", ct);
            user.AccessFailedCount++;
            var reachedLimit = user.AccessFailedCount >= attempts;
            if (reachedLimit)
            {
                user.LockoutEnd = now.AddMinutes(minutes);
                user.AccessFailedCount = 0;
            }

            Audit(user.UserName ?? userName, user.Id, false, reachedLimit ? LockedOut : InvalidCredentials, context, now);
            await db.SaveChangesAsync(ct);
            return reachedLimit
                ? new LoginResult(LoginStatus.LockedOut, null, user.LockoutEnd)
                : new LoginResult(LoginStatus.InvalidCredentials, null, null);
        }

        user.AccessFailedCount = 0;
        user.LockoutEnd = null;
        var tokens = await IssueAsync(user, Guid.NewGuid(), now, null, context, ct);
        Audit(user.UserName ?? userName, user.Id, true, Success, context, now);
        await db.SaveChangesAsync(ct);
        return new LoginResult(LoginStatus.Success, tokens, null);
    }

    public async Task<LoginResponse?> RefreshAsync(string refreshToken, RequestContext context, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        var now = clock.GetUtcNow();
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return null;
        }

        var hash = TokenHashing.Hash(refreshToken);
        var stored = await db.RefreshTokens.SingleOrDefaultAsync(x => x.TokenHash == hash, ct);
        if (stored is null)
        {
            Audit("", null, false, RefreshInvalid, context, now);
            await db.SaveChangesAsync(ct);
            return null;
        }

        var user = await db.Users.SingleOrDefaultAsync(x => x.Id == stored.UserId, ct);
        var userName = user?.UserName ?? "";
        if (stored.RevokedAt is not null)
        {
            await RevokeFamilyAsync(stored.UserId, stored.FamilyId, now, ct);
            Audit(userName, stored.UserId, false, RefreshReuse, context, now);
            await db.SaveChangesAsync(ct);
            return null;
        }

        if (stored.ExpiresAt <= now || stored.AbsoluteExpiresAt <= now || user is null || !user.IsActive)
        {
            stored.RevokedAt = now;
            Audit(userName, stored.UserId, false, RefreshExpired, context, now);
            await db.SaveChangesAsync(ct);
            return null;
        }

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var tokens = await IssueAsync(user, stored.FamilyId, now, stored.AbsoluteExpiresAt, context, ct);
            await db.SaveChangesAsync(ct);
            stored.RevokedAt = now;
            stored.ReplacedByTokenHash = TokenHashing.Hash(tokens.RefreshToken);
            stored.ReplacedByTokenId = await db.RefreshTokens.Where(x => x.TokenHash == stored.ReplacedByTokenHash).Select(x => x.Id).SingleAsync(ct);
            Audit(userName, stored.UserId, true, Success, context, now);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return tokens;
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<bool> LogoutAsync(int userId, string? refreshToken, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return false;
        }

        var hash = TokenHashing.Hash(refreshToken);
        var affected = await db.RefreshTokens
            .Where(x => x.UserId == userId && x.TokenHash == hash && x.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.RevokedAt, clock.GetUtcNow()).SetProperty(x => x.ModifiedAt, clock.GetUtcNow()).SetProperty(x => x.ModifiedBy, db.AuditActorId), ct);
        return affected == 1;
    }

    public async Task LogoutAllAsync(int userId, CancellationToken ct = default)
    {
        var now = clock.GetUtcNow();
        await db.RefreshTokens
            .Where(x => x.UserId == userId && x.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.RevokedAt, now).SetProperty(x => x.ModifiedAt, now).SetProperty(x => x.ModifiedBy, db.AuditActorId), ct);
    }

    public async Task<ChangePasswordResult> ChangePasswordAsync(int userId, ChangePasswordRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return new ChangePasswordResult(ChangePasswordStatus.InvalidCurrentPassword, []);
        }

        if (!await users.CheckPasswordAsync(user, request.CurrentPassword))
        {
            return new ChangePasswordResult(ChangePasswordStatus.InvalidCurrentPassword, []);
        }

        var result = await users.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            return new ChangePasswordResult(ChangePasswordStatus.Rejected, [.. result.Errors.Select(x => x.Description)]);
        }

        user.MustChangePassword = false;
        await db.SaveChangesAsync(ct);
        await LogoutAllAsync(userId, ct);
        return new ChangePasswordResult(ChangePasswordStatus.Success, []);
    }

    private async Task<LoginResponse> IssueAsync(
        ApplicationUser user,
        Guid familyId,
        DateTimeOffset now,
        DateTimeOffset? absoluteLimit,
        RequestContext context,
        CancellationToken ct)
    {
        var accessMinutes = await SettingAsync("AccessTokenMinutes", ct);
        var slidingHours = await SettingAsync("RefreshSlidingHours", ct);
        var absoluteDays = await SettingAsync("RefreshAbsoluteDays", ct);
        var absolute = absoluteLimit ?? now.AddDays(absoluteDays);
        var sliding = now.AddHours(slidingHours);
        var expires = sliding < absolute ? sliding : absolute;
        var token = TokenHashing.CreateOpaqueToken();
        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            FamilyId = familyId,
            TokenHash = TokenHashing.Hash(token),
            DeviceName = Trim(context.DeviceName, 256),
            UserAgent = Trim(context.UserAgent, 1024),
            Ip = Trim(context.Ip, 64),
            CreatedAt = now,
            ExpiresAt = expires,
            AbsoluteExpiresAt = absolute
        });

        var roles = await users.GetRolesAsync(user);
        var version = await permissions.GetVersionAsync(ct);
        var access = jwt.Create(user, roles, user.MustChangePassword, version, accessMinutes);
        return new LoginResponse(access, token, now.AddMinutes(accessMinutes), user.MustChangePassword);
    }

    private async Task RevokeFamilyAsync(int userId, Guid familyId, DateTimeOffset at, CancellationToken ct)
    {
        await db.RefreshTokens
            .Where(x => x.UserId == userId && x.FamilyId == familyId && x.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.RevokedAt, at).SetProperty(x => x.ModifiedAt, at).SetProperty(x => x.ModifiedBy, db.AuditActorId), ct);
    }

    private async Task<int> SettingAsync(string key, CancellationToken ct) =>
        int.Parse(await settings.GetAsync(key, ct), CultureInfo.InvariantCulture);

    private void Audit(string userName, int? userId, bool succeeded, string reason, RequestContext context, DateTimeOffset at) =>
        db.LoginAudits.Add(new LoginAudit
        {
            UserName = Trim(userName, 256) ?? "",
            UserId = userId,
            Succeeded = succeeded,
            Reason = reason,
            Ip = Trim(context.Ip, 64),
            UserAgent = Trim(context.UserAgent, 1024),
            At = at
        });

    private static string? Trim(string? value, int length) =>
        value is null ? null : value.Length <= length ? value : value[..length];
}
