using Erp.Application.Security;
using Erp.Contracts.Security;
using Erp.Domain.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Erp.Infrastructure.Security;

/// <summary>Focused collaborator for user administration; multi-step identity mutations are atomic.</summary>
public sealed class SecurityUserAdmin(SecurityDbContext db, UserManager<ApplicationUser> users)
{
    public async Task<PagedResult<UserListItem>> ListAsync(string? search, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);
        var query = db.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => (x.UserName ?? "").Contains(term) || x.DisplayName.Contains(term));
        }

        var total = await query.CountAsync(ct);
        var pageItems = await query.OrderBy(x => x.UserName).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        var roleMap = await RolesForAsync(pageItems.Select(x => x.Id).ToList(), ct);
        var items = pageItems.Select(x => new UserListItem(
            x.Id,
            x.UserName ?? "",
            x.DisplayName,
            x.IsActive,
            x.MustChangePassword,
            roleMap.GetValueOrDefault(x.Id, []))).ToList();
        return new PagedResult<UserListItem>(items, page, pageSize, total);
    }

    public Task<UserListItem> CreateAsync(CreateUserRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var userName = request.UserName?.Trim() ?? "";
        if (userName.Length == 0 || request.DisplayName?.Trim().Length is null or 0)
        {
            throw new ArgumentException("User name and display name are required.");
        }

        return SecurityAdminDb.InTransactionAsync(db, async token =>
        {
            if (await users.FindByNameAsync(userName) is not null)
            {
                throw new InvalidOperationException("A user with this name already exists.");
            }

            var roleNames = await ResolveRolesAsync(request.RoleIds, token);
            var user = new ApplicationUser
            {
                UserName = userName,
                DisplayName = request.DisplayName.Trim(),
                IsActive = true,
                MustChangePassword = request.MustChangePassword,
                LockoutEnabled = true,
                CreatedAt = DateTimeOffset.UtcNow
            };
            var created = await users.CreateAsync(user, request.Password ?? "");
            if (!created.Succeeded)
            {
                throw new ArgumentException(string.Join(" ", created.Errors.Select(x => x.Description)));
            }

            if (roleNames.Count > 0)
            {
                var assigned = await users.AddToRolesAsync(user, roleNames);
                if (!assigned.Succeeded)
                {
                    throw new ArgumentException(string.Join(" ", assigned.Errors.Select(x => x.Description)));
                }
            }

            return new UserListItem(user.Id, user.UserName!, user.DisplayName, user.IsActive, user.MustChangePassword, roleNames.Order(StringComparer.Ordinal).ToList());
        }, ct);
    }

    public Task<UserListItem> UpdateAsync(int id, UpdateUserRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.DisplayName?.Trim().Length is null or 0)
        {
            throw new ArgumentException("Display name is required.");
        }

        return SecurityAdminDb.InTransactionAsync(db, async token =>
        {
            var user = await users.FindByIdAsync(id.ToString()) ?? throw new KeyNotFoundException("User not found.");
            var roleNames = await ResolveRolesAsync(request.RoleIds, token);
            user.DisplayName = request.DisplayName.Trim();
            user.IsActive = request.IsActive;
            await db.SaveChangesAsync(token);

            var current = await users.GetRolesAsync(user);
            var toAdd = roleNames.Where(x => !current.Contains(x, StringComparer.Ordinal)).ToList();
            var toRemove = current.Where(x => !roleNames.Contains(x, StringComparer.Ordinal)).ToList();
            if (toAdd.Count > 0)
            {
                var added = await users.AddToRolesAsync(user, toAdd);
                if (!added.Succeeded)
                {
                    throw new ArgumentException(string.Join(" ", added.Errors.Select(x => x.Description)));
                }
            }

            if (toRemove.Count > 0)
            {
                var removed = await users.RemoveFromRolesAsync(user, toRemove);
                if (!removed.Succeeded)
                {
                    throw new ArgumentException(string.Join(" ", removed.Errors.Select(x => x.Description)));
                }
            }

            if (!user.IsActive)
            {
                await RevokeSessionsAsync(user.Id, token);
            }

            return new UserListItem(user.Id, user.UserName ?? "", user.DisplayName, user.IsActive, user.MustChangePassword, roleNames.Order(StringComparer.Ordinal).ToList());
        }, ct);
    }

    public Task DeleteAsync(int id, CancellationToken ct = default) =>
        SecurityAdminDb.InTransactionAsync(db, async token =>
        {
            var user = await users.FindByIdAsync(id.ToString()) ?? throw new KeyNotFoundException("User not found.");
            if (await db.LoginAudits.AnyAsync(x => x.UserId == id, token) || await db.RefreshTokens.AnyAsync(x => x.UserId == id, token))
            {
                throw new InvalidOperationException("The user has security history; deactivate the account instead of deleting it.");
            }

            var deleted = await users.DeleteAsync(user);
            if (!deleted.Succeeded)
            {
                throw new InvalidOperationException(string.Join(" ", deleted.Errors.Select(x => x.Description)));
            }
        }, ct);

    public Task ResetPasswordAsync(int id, ResetPasswordRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return SecurityAdminDb.InTransactionAsync(db, async token =>
        {
            var user = await users.FindByIdAsync(id.ToString()) ?? throw new KeyNotFoundException("User not found.");
            var resetToken = await users.GeneratePasswordResetTokenAsync(user);
            var result = await users.ResetPasswordAsync(user, resetToken, request.NewPassword ?? "");
            if (!result.Succeeded)
            {
                throw new ArgumentException(string.Join(" ", result.Errors.Select(x => x.Description)));
            }

            user.MustChangePassword = request.MustChangePassword;
            await db.SaveChangesAsync(token);
            await RevokeSessionsAsync(id, token);
        }, ct);
    }

    public Task<UserListItem> ToggleActiveAsync(int id, CancellationToken ct = default) =>
        SecurityAdminDb.InTransactionAsync(db, async token =>
        {
            var user = await users.FindByIdAsync(id.ToString()) ?? throw new KeyNotFoundException("User not found.");
            user.IsActive = !user.IsActive;
            await db.SaveChangesAsync(token);
            if (!user.IsActive)
            {
                await RevokeSessionsAsync(id, token);
            }

            var roleNames = await users.GetRolesAsync(user);
            return new UserListItem(user.Id, user.UserName ?? "", user.DisplayName, user.IsActive, user.MustChangePassword, roleNames.Order(StringComparer.Ordinal).ToList());
        }, ct);

    private async Task<Dictionary<int, IReadOnlyList<string>>> RolesForAsync(IReadOnlyCollection<int> userIds, CancellationToken ct)
    {
        if (userIds.Count == 0)
        {
            return [];
        }

        var rows = await (from userRole in db.UserRoles.AsNoTracking()
            join role in db.Roles.AsNoTracking() on userRole.RoleId equals role.Id
            where userIds.Contains(userRole.UserId)
            select new { userRole.UserId, Name = role.Name ?? "" }).ToListAsync(ct);
        return rows.GroupBy(x => x.UserId).ToDictionary(
            group => group.Key,
            group => (IReadOnlyList<string>)group.Select(x => x.Name).Order(StringComparer.Ordinal).ToList());
    }

    private async Task<IReadOnlyList<string>> ResolveRolesAsync(IReadOnlyCollection<int>? roleIds, CancellationToken ct)
    {
        var ids = (roleIds ?? []).Distinct().ToList();
        if (ids.Count == 0)
        {
            return [];
        }

        var names = await db.Roles.Where(x => ids.Contains(x.Id)).Select(x => x.Name!).ToListAsync(ct);
        if (names.Count != ids.Count)
        {
            throw new ArgumentException("One or more roles do not exist.");
        }

        return names;
    }

    private async Task RevokeSessionsAsync(int userId, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        await db.RefreshTokens.Where(x => x.UserId == userId && x.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.RevokedAt, now).SetProperty(x => x.ModifiedAt, now).SetProperty(x => x.ModifiedBy, db.AuditActorId), ct);
    }
}
