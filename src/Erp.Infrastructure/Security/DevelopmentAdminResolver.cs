using Erp.Application.Security;
using Erp.Contracts.Security;
using Microsoft.EntityFrameworkCore;

namespace Erp.Infrastructure.Security;

public sealed class DevelopmentAdminResolver(SecurityDbContext db, IMeService me) : IDevelopmentAdminResolver
{
    public async Task<MeResponse?> ResolveAsync(CancellationToken ct = default)
    {
        var id = await (from user in db.Users.AsNoTracking()
            join membership in db.UserRoles.AsNoTracking() on user.Id equals membership.UserId
            join role in db.Roles.AsNoTracking() on membership.RoleId equals role.Id
            where user.NormalizedUserName == SecurityBootstrapper.AdminUserName.ToUpperInvariant()
                && user.IsActive && role.NormalizedName == "ADMINISTRATOR"
            select (int?)user.Id).SingleOrDefaultAsync(ct);
        return id is { } userId ? await me.GetAsync(userId, ct) : null;
    }
}
