using Erp.Application.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Erp.Infrastructure.Common.Auditing;
namespace Erp.Infrastructure.Security;

public static class SecurityServiceCollectionExtensions
{
    public static IServiceCollection AddErpSecurity(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddSingleton(TimeProvider.System);
        services.AddHttpContextAccessor();
        services.AddScoped<SecurityAuditInterceptor>();
        if (!configuration.GetValue("Security:Enabled", true)) return services;

        services.AddSingleton(JwtOptions.FromConfiguration(configuration));
        services.AddScoped<JwtTokenService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddMemoryCache();

        var connectionString = configuration.GetConnectionString("Erp");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:Erp must be configured in user-secrets (development) or an environment variable (production).");
        }

        services.AddDbContext<SecurityDbContext>(options =>
        {
            options.UseSqlServer(connectionString, sql => sql.MigrationsAssembly(typeof(SecurityDbContext).Assembly.FullName));
            options.ReplaceService<IModelCacheKeyFactory, SecurityModelCacheKeyFactory>();
        });

        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.Password.RequiredLength = 1;
                options.Password.RequiredUniqueChars = 1;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.User.RequireUniqueEmail = false;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = int.MaxValue;
            })
            .AddRoles<ApplicationRole>()
            .AddEntityFrameworkStores<SecurityDbContext>().AddUserStore<AuditedUserStore>()
            .AddDefaultTokenProviders()
            .AddPasswordValidator<SecurityPasswordValidator>();

        services.AddScoped<IPermissionService, PermissionService>();
        services.AddScoped<ISecuritySettings, SecuritySettings>();
        services.AddScoped<IRefreshTokenStore, RefreshTokenStore>();
        services.AddScoped<IPermissionNodeStore, PermissionNodeStore>();
        services.AddScoped<PermissionNodeService>();

        services.AddScoped<IMeService, MeService>();
        services.AddScoped<IDevelopmentAdminResolver, DevelopmentAdminResolver>();
        services.AddScoped<ISessionService, SessionService>();
        services.AddScoped<SecurityUserAdmin>();
        services.AddScoped<SecurityRoleAdmin>();
        services.AddScoped<SecurityPermissionAdmin>();
        services.AddScoped<SecuritySettingsAdmin>();
        services.AddScoped<SecurityAuditAdmin>();
        services.AddScoped<ISecurityAdminService, SecurityAdminService>();
        services.AddScoped<SecurityBootstrapper>();
        return services;
    }
}
