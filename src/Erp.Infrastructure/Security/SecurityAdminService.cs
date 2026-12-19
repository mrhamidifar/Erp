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
public sealed partial class SecurityAdminService(
    SecurityDbContext db,
    UserManager<ApplicationUser> users,
    RoleManager<ApplicationRole> roles,
    PermissionNodeService nodes,
    ISecuritySettings settings) : ISecurityAdminService
{
    private const string AdministratorRoleName = "administrator";
}
