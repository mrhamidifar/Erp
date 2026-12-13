using Erp.Domain.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Erp.Infrastructure.Security;

/// <summary>
/// Creates the first administrator account and fails fast when its initial password is not configured.
/// The password is read only from configuration (user-secrets in development, environment variables in production).
/// </summary>
public sealed class SecurityBootstrapper(SecurityDbContext db, IConfiguration configuration)
{
    public const string AdminUserName = "admin";
    public const string PasswordConfigurationKey = "Security:AdminInitialPassword";
    public const string PasswordEnvironmentVariable = "ERP_ADMIN_INITIAL_PASSWORD";

    public async Task InitializeAsync(bool ensureSchema, CancellationToken ct = default)
    {
        string? password = null;
        var usersExist = false;
        if (!ensureSchema)
        {
            usersExist = await db.Users.AnyAsync(ct);
        }

        if (!usersExist)
        {
            password = configuration[PasswordConfigurationKey];
            if (string.IsNullOrWhiteSpace(password))
            {
                password = Environment.GetEnvironmentVariable(PasswordEnvironmentVariable);
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException(
                    $"Security seed requires the initial administrator password. Configure '{PasswordConfigurationKey}' " +
                    $"in user-secrets (development) or the '{PasswordEnvironmentVariable}' environment variable (production). " +
                    "No password was found, so no administrator account was created.");
            }
        }

        if (ensureSchema)
        {
            await db.Database.MigrateAsync(ct);
            usersExist = await db.Users.AnyAsync(ct);
        }

        if (usersExist)
        {
            return;
        }

        var role = await db.Roles.SingleAsync(x => x.Name == "administrator", ct);
        var admin = new ApplicationUser
        {
            UserName = AdminUserName,
            NormalizedUserName = AdminUserName.ToUpperInvariant(),
            DisplayName = "Administrator",
            IsActive = true,
            MustChangePassword = true,
            CreatedAt = DateTimeOffset.UtcNow,
            SecurityStamp = Guid.NewGuid().ToString("N"),
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        admin.PasswordHash = new PasswordHasher<ApplicationUser>().HashPassword(admin, password!);
        db.Users.Add(admin);
        await db.SaveChangesAsync(ct);
        db.UserRoles.Add(new ApplicationUserRole { UserId = admin.Id, RoleId = role.Id });
        await db.SaveChangesAsync(ct);
    }
}
