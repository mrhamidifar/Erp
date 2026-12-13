using System.Globalization;
using System.Text;
using Erp.Application.Security;
using Erp.Contracts.Security;
using Erp.Domain.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Erp.Infrastructure.Security;

/// <summary>
/// Administrative operations for users, roles, the permission tree, role grants, security settings
/// and the login audit. Every mutation goes through the security context so PermissionVersion is
/// incremented atomically.
/// </summary>
public sealed class SecurityAdminService(
    SecurityDbContext db,
    UserManager<ApplicationUser> users,
    RoleManager<ApplicationRole> roles,
    PermissionNodeService nodes,
    ISecuritySettings settings) : ISecurityAdminService
{
    public async Task<IReadOnlyList<NodeKindDto>> ListKindsAsync(CancellationToken ct = default) =>
        await db.NodeKinds.AsNoTracking().OrderBy(x => x.Depth).Select(x => new NodeKindDto(x.Id,x.Code,x.Title,x.Depth)).ToListAsync(ct);
    public async Task<IReadOnlyList<ActionCatalogDto>> ListActionsAsync(CancellationToken ct = default) =>
        await db.Actions.AsNoTracking().OrderBy(x => x.SortOrder).Select(x => new ActionCatalogDto(x.Id,x.Code,x.Title,x.SortOrder)).ToListAsync(ct);

    private const string AdministratorRoleName = "administrator";

    public async Task<PagedResult<UserListItem>> ListUsersAsync(string? search, int page, int pageSize, CancellationToken ct = default)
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

    public async Task<UserListItem> CreateUserAsync(CreateUserRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var userName = request.UserName?.Trim() ?? "";
        if (userName.Length == 0 || request.DisplayName?.Trim().Length is null or 0)
        {
            throw new ArgumentException("User name and display name are required.");
        }

        if (await users.FindByNameAsync(userName) is not null)
        {
            throw new InvalidOperationException("A user with this name already exists.");
        }

        var roleNames = await ResolveRolesAsync(request.RoleIds, ct);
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
    }

    public async Task<UserListItem> UpdateUserAsync(int id, UpdateUserRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var user = await users.FindByIdAsync(id.ToString()) ?? throw new KeyNotFoundException("User not found.");
        if (request.DisplayName?.Trim().Length is null or 0)
        {
            throw new ArgumentException("Display name is required.");
        }

        var roleNames = await ResolveRolesAsync(request.RoleIds, ct);
        user.DisplayName = request.DisplayName.Trim();
        user.IsActive = request.IsActive;
        await db.SaveChangesAsync(ct);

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
            await RevokeSessionsAsync(user.Id, ct);
        }

        return new UserListItem(user.Id, user.UserName ?? "", user.DisplayName, user.IsActive, user.MustChangePassword, roleNames.Order(StringComparer.Ordinal).ToList());
    }

    public async Task DeleteUserAsync(int id, CancellationToken ct = default)
    {
        var user = await users.FindByIdAsync(id.ToString()) ?? throw new KeyNotFoundException("User not found.");
        if (await db.LoginAudits.AnyAsync(x => x.UserId == id, ct) || await db.RefreshTokens.AnyAsync(x => x.UserId == id, ct))
        {
            throw new InvalidOperationException("The user has security history; deactivate the account instead of deleting it.");
        }

        var deleted = await users.DeleteAsync(user);
        if (!deleted.Succeeded)
        {
            throw new InvalidOperationException(string.Join(" ", deleted.Errors.Select(x => x.Description)));
        }
    }

    public async Task ResetPasswordAsync(int id, ResetPasswordRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var user = await users.FindByIdAsync(id.ToString()) ?? throw new KeyNotFoundException("User not found.");
        var token = await users.GeneratePasswordResetTokenAsync(user);
        var result = await users.ResetPasswordAsync(user, token, request.NewPassword ?? "");
        if (!result.Succeeded)
        {
            throw new ArgumentException(string.Join(" ", result.Errors.Select(x => x.Description)));
        }

        user.MustChangePassword = request.MustChangePassword;
        await db.SaveChangesAsync(ct);
        await RevokeSessionsAsync(id, ct);
    }

    public async Task<UserListItem> ToggleUserActiveAsync(int id, CancellationToken ct = default)
    {
        var user = await users.FindByIdAsync(id.ToString()) ?? throw new KeyNotFoundException("User not found.");
        user.IsActive = !user.IsActive;
        await db.SaveChangesAsync(ct);
        if (!user.IsActive)
        {
            await RevokeSessionsAsync(id, ct);
        }

        var roleNames = await users.GetRolesAsync(user);
        return new UserListItem(user.Id, user.UserName ?? "", user.DisplayName, user.IsActive, user.MustChangePassword, roleNames.Order(StringComparer.Ordinal).ToList());
    }

    public async Task<IReadOnlyList<RoleListItem>> ListRolesAsync(CancellationToken ct = default)
    {
        var counts = await (from userRole in db.UserRoles.AsNoTracking()
            group userRole by userRole.RoleId into groupByRole
            select new { RoleId = groupByRole.Key, Count = groupByRole.Count() }).ToDictionaryAsync(x => x.RoleId, x => x.Count, ct);
        var grants = await (from grant in db.RolePermissions.AsNoTracking()
            group grant by grant.RoleId into groupByRole
            select new { RoleId = groupByRole.Key, Count = groupByRole.Count() }).ToDictionaryAsync(x => x.RoleId, x => x.Count, ct);
        var rolesList = await db.Roles.AsNoTracking().OrderBy(x => x.Name).ToListAsync(ct);
        return rolesList.Select(x => new RoleListItem(x.Id, x.Name ?? "", x.Description, counts.GetValueOrDefault(x.Id), grants.GetValueOrDefault(x.Id))).ToList();
    }

    public async Task<RoleListItem> CreateRoleAsync(RoleRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var name = request.Name?.Trim() ?? "";
        if (name.Length == 0)
        {
            throw new ArgumentException("Role name is required.");
        }

        if (await roles.FindByNameAsync(name) is not null)
        {
            throw new InvalidOperationException("A role with this name already exists.");
        }

        var role = new ApplicationRole { Name = name, Description = request.Description?.Trim() };
        var created = await roles.CreateAsync(role);
        if (!created.Succeeded)
        {
            throw new ArgumentException(string.Join(" ", created.Errors.Select(x => x.Description)));
        }

        return new RoleListItem(role.Id, role.Name, role.Description, 0, 0);
    }

    public async Task<RoleListItem> UpdateRoleAsync(int id, RoleRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var role = await roles.FindByIdAsync(id.ToString()) ?? throw new KeyNotFoundException("Role not found.");
        var name = request.Name?.Trim() ?? "";
        if (name.Length == 0)
        {
            throw new ArgumentException("Role name is required.");
        }

        if (!string.Equals(role.NormalizedName, AdministratorRoleName.ToUpperInvariant(), StringComparison.Ordinal)
            && !string.Equals(role.Name, name, StringComparison.Ordinal)
            && await roles.FindByNameAsync(name) is not null)
        {
            throw new InvalidOperationException("A role with this name already exists.");
        }

        if (string.Equals(role.NormalizedName, AdministratorRoleName.ToUpperInvariant(), StringComparison.Ordinal)
            && !string.Equals(role.Name, name, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The administrator role cannot be renamed.");
        }

        role.Name = name;
        role.Description = request.Description?.Trim();
        var updated = await roles.UpdateAsync(role);
        if (!updated.Succeeded)
        {
            throw new ArgumentException(string.Join(" ", updated.Errors.Select(x => x.Description)));
        }

        var userCount = await db.UserRoles.CountAsync(x => x.RoleId == id, ct);
        var grantCount = await db.RolePermissions.CountAsync(x => x.RoleId == id, ct);
        return new RoleListItem(role.Id, role.Name, role.Description, userCount, grantCount);
    }

    public async Task DeleteRoleAsync(int id, CancellationToken ct = default)
    {
        var role = await roles.FindByIdAsync(id.ToString()) ?? throw new KeyNotFoundException("Role not found.");
        if (string.Equals(role.NormalizedName, AdministratorRoleName.ToUpperInvariant(), StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The administrator role cannot be deleted.");
        }

        if (await db.UserRoles.AnyAsync(x => x.RoleId == id, ct) || await db.RolePermissions.AnyAsync(x => x.RoleId == id, ct))
        {
            throw new InvalidOperationException("The role is assigned to users or permissions; remove those first.");
        }

        var deleted = await roles.DeleteAsync(role);
        if (!deleted.Succeeded)
        {
            throw new InvalidOperationException(string.Join(" ", deleted.Errors.Select(x => x.Description)));
        }
    }

    public async Task<IReadOnlyList<PermissionNodeDto>> ListNodesAsync(CancellationToken ct = default)
    {
        var kinds = await KindMapAsync(ct);
        var all = await db.PermissionNodes.AsNoTracking().OrderBy(x => x.Key).ToListAsync(ct);
        return all.Select(x => Map(x, kinds)).ToList();
    }

    public async Task<PermissionNodeDto> CreateNodeAsync(CreateNodeRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var created = await nodes.CreateAsync(request.ParentId, request.Code ?? "", request.Title ?? "", ct);
        var kinds = await KindMapAsync(ct);
        return Map(created, kinds);
    }

    public async Task<PermissionNodeDto> UpdateNodeAsync(int id, UpdateNodeRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var node = await db.PermissionNodes.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new KeyNotFoundException("Permission node not found.");
        if (!string.Equals(node.Code, request.Code, StringComparison.Ordinal))
        {
            await nodes.RenameAsync(id, request.Code ?? "", ct);
            node = await db.PermissionNodes.SingleAsync(x => x.Id == id, ct);
        }

        node.Title = request.Title?.Trim() ?? "";
        if (node.Title.Length == 0)
        {
            throw new ArgumentException("Title is required.");
        }

        await db.SaveChangesAsync(ct);
        var kinds = await KindMapAsync(ct);
        return Map(node, kinds);
    }

    public async Task<PermissionNodeDto> MoveNodeAsync(int id, MoveNodeRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        await nodes.MoveAsync(id, request.ParentId, ct);
        var node = await db.PermissionNodes.AsNoTracking().SingleAsync(x => x.Id == id, ct);
        var kinds = await KindMapAsync(ct);
        return Map(node, kinds);
    }

    public async Task DeactivateNodeAsync(int id, CancellationToken ct = default)
    {
        var node = await db.PermissionNodes.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new KeyNotFoundException("Permission node not found.");
        if (!node.IsActive)
        {
            return;
        }

        node.IsActive = false;
        await db.SaveChangesAsync(ct);
    }

    public async Task<RolePermissionsResponse> GetRolePermissionsAsync(int roleId, CancellationToken ct = default)
    {
        if (!await db.Roles.AnyAsync(x => x.Id == roleId, ct))
        {
            throw new KeyNotFoundException("Role not found.");
        }

        var nodeIds = await db.RolePermissions.AsNoTracking().Where(x => x.RoleId == roleId).Select(x => x.NodeId).OrderBy(x => x).ToListAsync(ct);
        return new RolePermissionsResponse(roleId, nodeIds);
    }

    public async Task<RolePermissionsResponse> SetRolePermissionsAsync(int roleId, UpdateRolePermissionsRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!await db.Roles.AnyAsync(x => x.Id == roleId, ct))
        {
            throw new KeyNotFoundException("Role not found.");
        }

        var ids = (request.NodeIds ?? []).Distinct().ToList();
        var existingCount = await db.PermissionNodes.CountAsync(x => ids.Contains(x.Id), ct);
        if (existingCount != ids.Count)
        {
            throw new ArgumentException("One or more permission nodes do not exist.");
        }

        var current = await db.RolePermissions.Where(x => x.RoleId == roleId).ToListAsync(ct);
        db.RolePermissions.RemoveRange(current.Where(x => !ids.Contains(x.NodeId)));
        var retained = current.Select(x => x.NodeId).ToHashSet();
        db.RolePermissions.AddRange(ids.Where(nodeId => !retained.Contains(nodeId)).Select(nodeId => new RolePermission { RoleId = roleId, NodeId = nodeId }));
        await db.SaveChangesAsync(ct);
        return new RolePermissionsResponse(roleId, ids.Order().ToList());
    }

    public async Task<IReadOnlyList<SecuritySettingDto>> ListSettingsAsync(CancellationToken ct = default)
    {
        var all = await db.Settings.AsNoTracking().OrderBy(x => x.Key).ToListAsync(ct);
        return all.Select(x => new SecuritySettingDto(x.Key, x.Value, x.Title)).ToList();
    }

    public async Task<SecuritySettingDto> UpdateSettingAsync(string key, UpdateSecuritySettingRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var setting = await db.Settings.AsNoTracking().SingleOrDefaultAsync(x => x.Key == key, ct) ?? throw new KeyNotFoundException("Security setting not found.");
        await settings.SetAsync(key, request.Value ?? "", ct);
        return new SecuritySettingDto(setting.Key, request.Value ?? "", setting.Title);
    }

    public async Task<PagedResult<LoginAuditDto>> QueryAuditsAsync(AuditQuery query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 200);
        var filtered = FilterAudits(query);
        var total = await filtered.CountAsync(ct);
        var items = await filtered.OrderByDescending(x => x.At).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new LoginAuditDto(x.Id, x.UserName, x.UserId, x.Succeeded, x.Reason, x.Ip, x.UserAgent, x.At))
            .ToListAsync(ct);
        return new PagedResult<LoginAuditDto>(items, page, pageSize, total);
    }

    public async Task<string> ExportAuditsCsvAsync(AuditQuery query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var rows = await FilterAudits(query).OrderByDescending(x => x.At).Take(10_000)
            .Select(x => new LoginAuditDto(x.Id, x.UserName, x.UserId, x.Succeeded, x.Reason, x.Ip, x.UserAgent, x.At))
            .ToListAsync(ct);
        var csv = new StringBuilder("\uFEFF");
        csv.AppendLine("At,UserName,UserId,Succeeded,Reason,Ip,UserAgent");
        foreach (var row in rows)
        {
            csv.Append(Csv(row.At.ToString("O", CultureInfo.InvariantCulture))).Append(',')
                .Append(Csv(row.UserName)).Append(',')
                .Append(Csv(row.UserId?.ToString())).Append(',')
                .Append(row.Succeeded ? "true" : "false").Append(',')
                .Append(Csv(row.Reason)).Append(',')
                .Append(Csv(row.Ip)).Append(',')
                .Append(Csv(row.UserAgent)).AppendLine();
        }

        return csv.ToString();
    }

    private IQueryable<LoginAudit> FilterAudits(AuditQuery query)
    {
        var filtered = db.LoginAudits.AsNoTracking();
        if (query.From is { } from)
        {
            filtered = filtered.Where(x => x.At >= from);
        }

        if (query.To is { } to)
        {
            filtered = filtered.Where(x => x.At <= to);
        }

        if (!string.IsNullOrWhiteSpace(query.UserName))
        {
            var term = query.UserName.Trim();
            filtered = filtered.Where(x => x.UserName.Contains(term));
        }

        if (query.Succeeded is { } succeeded)
        {
            filtered = filtered.Where(x => x.Succeeded == succeeded);
        }

        return filtered;
    }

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

    private async Task<Dictionary<int, string>> KindMapAsync(CancellationToken ct) =>
        await db.NodeKinds.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Code, ct);

    private static PermissionNodeDto Map(PermissionNode node, IReadOnlyDictionary<int, string> kinds) => new(
        node.Id,
        node.ParentId,
        node.NodeKindId,
        kinds.GetValueOrDefault(node.NodeKindId, ""),
        node.Code,
        node.Title,
        node.SortOrder,
        node.IsActive,
        node.Key,
        node.Depth);

    private async Task RevokeSessionsAsync(int userId, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        await db.RefreshTokens.Where(x => x.UserId == userId && x.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.RevokedAt, now).SetProperty(x => x.ModifiedAt, now).SetProperty(x => x.ModifiedBy, db.AuditActorId), ct);
    }

    private static string Csv(string? value) => value is null ? "" : "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
}
