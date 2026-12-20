using Erp.Contracts.Security;
using Erp.Domain.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Erp.Infrastructure.Security;

/// <summary>Focused collaborator for role administration.</summary>
public sealed class SecurityRoleAdmin(SecurityDbContext db, RoleManager<ApplicationRole> roles)
{
    private const string AdministratorRoleName = "administrator";

    public async Task<IReadOnlyList<RoleListItem>> ListAsync(CancellationToken ct = default)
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

    public Task<RoleListItem> CreateAsync(RoleRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var name = request.Name?.Trim() ?? "";
        if (name.Length == 0)
        {
            throw new ArgumentException("Role name is required.");
        }

        return SecurityAdminDb.InTransactionAsync(db, async _ =>
        {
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
        }, ct);
    }

    public Task<RoleListItem> UpdateAsync(int id, RoleRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var name = request.Name?.Trim() ?? "";
        if (name.Length == 0)
        {
            throw new ArgumentException("Role name is required.");
        }

        return SecurityAdminDb.InTransactionAsync(db, async token =>
        {
            var role = await roles.FindByIdAsync(id.ToString()) ?? throw new KeyNotFoundException("Role not found.");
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

            var userCount = await db.UserRoles.CountAsync(x => x.RoleId == id, token);
            var grantCount = await db.RolePermissions.CountAsync(x => x.RoleId == id, token);
            return new RoleListItem(role.Id, role.Name, role.Description, userCount, grantCount);
        }, ct);
    }

    public Task DeleteAsync(int id, CancellationToken ct = default) =>
        SecurityAdminDb.InTransactionAsync(db, async token =>
        {
            var role = await roles.FindByIdAsync(id.ToString()) ?? throw new KeyNotFoundException("Role not found.");
            if (string.Equals(role.NormalizedName, AdministratorRoleName.ToUpperInvariant(), StringComparison.Ordinal))
            {
                throw new InvalidOperationException("The administrator role cannot be deleted.");
            }

            if (await db.UserRoles.AnyAsync(x => x.RoleId == id, token) || await db.RolePermissions.AnyAsync(x => x.RoleId == id, token))
            {
                throw new InvalidOperationException("The role is assigned to users or permissions; remove those first.");
            }

            var deleted = await roles.DeleteAsync(role);
            if (!deleted.Succeeded)
            {
                throw new InvalidOperationException(string.Join(" ", deleted.Errors.Select(x => x.Description)));
            }
        }, ct);
}
