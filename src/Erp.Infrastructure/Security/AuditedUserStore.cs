using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Erp.Infrastructure.Security;

/// <summary>Identity's Find-based membership lookup bypasses query filters; use filtered queries.</summary>
public sealed class AuditedUserStore(SecurityDbContext context, IdentityErrorDescriber? describer = null)
    : UserStore<ApplicationUser, ApplicationRole, SecurityDbContext, int, ApplicationUserClaim, ApplicationUserRole, ApplicationUserLogin, ApplicationUserToken, ApplicationRoleClaim>(context, describer)
{
    protected override Task<ApplicationUserRole?> FindUserRoleAsync(int userId, int roleId, CancellationToken cancellationToken) =>
        Context.UserRoles.SingleOrDefaultAsync(x => x.UserId == userId && x.RoleId == roleId, cancellationToken);

    public override async Task AddToRoleAsync(ApplicationUser user, string normalizedRoleName, CancellationToken cancellationToken = default)
    {
        var role = await Context.Roles.SingleAsync(x => x.NormalizedName == normalizedRoleName, cancellationToken);
        var previous = await Context.UserRoles.IgnoreQueryFilters().SingleOrDefaultAsync(x => x.UserId == user.Id && x.RoleId == role.Id, cancellationToken);
        if (previous is not null)
        {
            previous.DeletedAt = null;
            previous.DeletedBy = null;
            return;
        }
        await base.AddToRoleAsync(user, normalizedRoleName, cancellationToken);
    }
}
