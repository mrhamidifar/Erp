using System.Globalization;
using Erp.Application.Security;
using Erp.Contracts.Security;
using Microsoft.EntityFrameworkCore;

namespace Erp.Infrastructure.Security;

public sealed class MeService(SecurityDbContext db, IPermissionService permissions, ISecuritySettings settings) : IMeService
{
    public async Task<MeResponse?> GetAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Id == userId, ct);
        if (user is null)
        {
            return null;
        }

        var roles = await (from userRole in db.UserRoles.AsNoTracking()
            join role in db.Roles.AsNoTracking() on userRole.RoleId equals role.Id
            where userRole.UserId == userId
            orderby role.Name
            select role.Name!).ToListAsync(ct);
        var keys = await permissions.ListGrantedKeysAsync(userId, ct);
        var version = await permissions.GetVersionAsync(ct);
        var idle = int.Parse(await settings.GetAsync("IdleTimeoutMinutes", ct), CultureInfo.InvariantCulture);
        var access = int.Parse(await settings.GetAsync("AccessTokenMinutes", ct), CultureInfo.InvariantCulture);
        return new MeResponse(user.Id, user.UserName ?? "", user.DisplayName, roles, keys, version, user.MustChangePassword, idle, access);
    }
}
