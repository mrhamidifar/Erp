using Erp.Domain.Security;
using Erp.Infrastructure.Security;
using Erp.Infrastructure.Ui;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Erp.Api.Tests;

/// <summary>
/// Hosts the real API pipeline on an isolated in-memory SQLite database. The SQL Server provider is
/// replaced only for the test host; the production registration is exercised by the migration checks.
/// </summary>
public sealed class ErpApiFactory : WebApplicationFactory<Program>
{
    public const string OperatorUserName = "operator";
    public const string ViewerUserName = "viewer";
    public const string LockoutUserName = "lockout";
    public const string NewbieUserName = "newbie";
    public static readonly string OperatorPassword = "Aa9!" + Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
    public static readonly string ViewerPassword = "Aa9!" + Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
    public static readonly string LockoutPassword = "Aa9!" + Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
    public static readonly string NewbiePassword = "Aa9!" + Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
    public static readonly string ChangedPassword = "Aa9!" + Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
    public static readonly string JwtSigningKey = "Aa9!" + Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));

    private readonly SqliteConnection connection = new("Data Source=:memory:");
    private readonly SemaphoreSlim gate = new(1, 1);
    private bool initialized;

    public ErpApiFactory() : this(false)
    {
    }

    internal ErpApiFactory(bool omitJwtConfiguration)
    {
        OmitJwtConfiguration = omitJwtConfiguration;
    }

    public bool? SecurityEnabled { get; set; } = true;
    public bool OmitJwtConfiguration { get; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        // WebApplicationFactory applies ConfigureAppConfiguration only while the host is built, which is
        // after Program reads builder.Configuration. Environment variables are part of the default
        // configuration sources and are therefore visible to the entry point on the first line.
        Environment.SetEnvironmentVariable("ConnectionStrings__Erp", "Server=127.0.0.1;Database=ErpApiTests;User Id=sa;Password=***;TrustServerCertificate=true");
        Environment.SetEnvironmentVariable("Security__Jwt__Issuer", "Erp.Tests");
        Environment.SetEnvironmentVariable("Security__Jwt__Audience", "Erp.Tests");
        Environment.SetEnvironmentVariable("Security__Jwt__SigningKey", OmitJwtConfiguration ? null : JwtSigningKey);
        Environment.SetEnvironmentVariable("Security__BootstrapOnStartup", "false");
        Environment.SetEnvironmentVariable("Security__ApplyMigrationsOnStartup", "false");
        Environment.SetEnvironmentVariable("Security__Enabled", SecurityEnabled?.ToString());
        if (SecurityEnabled == false)
        {
            foreach (var key in new[] { "ConnectionStrings__Erp", "Security__Jwt__Issuer", "Security__Jwt__Audience", "Security__Jwt__SigningKey", "Security__BootstrapOnStartup", "Security__ApplyMigrationsOnStartup" })
                Environment.SetEnvironmentVariable(key, null);
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, configuration) =>
            {
                configuration.Sources.Clear();
                configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["Security:Enabled"] = "false" });
            });
            return;
        }
        // Avoid local Development settings/user-secrets supplying the key omitted by this regression.
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["ConnectionStrings:Erp"] = "Server=127.0.0.1;Database=ErpApiTests;User Id=sa;Password=***;TrustServerCertificate=true",
                ["Security:Jwt:Issuer"] = "Erp.Tests",
                ["Security:Jwt:Audience"] = "Erp.Tests",
                ["Security:Jwt:SigningKey"] = OmitJwtConfiguration ? null : JwtSigningKey,
                ["Security:Enabled"] = SecurityEnabled?.ToString(),
                ["Security:BootstrapOnStartup"] = "false",
                ["Security:ApplyMigrationsOnStartup"] = "false"
            }));
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<SecurityDbContext>();
            services.RemoveAll<DbContextOptions<SecurityDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<SecurityDbContext>>();
            services.AddDbContext<SecurityDbContext>(options =>
            {
                options.UseSqlite(connection);
                options.ReplaceService<IModelCacheKeyFactory, SecurityModelCacheKeyFactory>();
            });
            services.RemoveAll<UiPreferencesDbContext>();
            services.RemoveAll<DbContextOptions<UiPreferencesDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<UiPreferencesDbContext>>();
            services.AddDbContext<UiPreferencesDbContext>(options => options.UseSqlite(connection));
        });
    }

    public async Task<HttpClient> CreateApiClientAsync()
    {
        if (SecurityEnabled != false) await EnsureSeededAsync();
        return CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            gate.Dispose();
            connection.Dispose();
        }
    }

    private async Task EnsureSeededAsync()
    {
        if (initialized)
        {
            return;
        }

        await gate.WaitAsync();
        try
        {
            if (initialized)
            {
                return;
            }

            await connection.OpenAsync();
            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<SecurityDbContext>();
            await db.Database.EnsureCreatedAsync();
            var uiDb = scope.ServiceProvider.GetRequiredService<UiPreferencesDbContext>();
            await uiDb.Database.GetService<Microsoft.EntityFrameworkCore.Storage.IRelationalDatabaseCreator>().CreateTablesAsync();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var roles = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
            var administrator = await roles.FindByNameAsync("administrator")
                ?? throw new InvalidOperationException("The administrator role seed is missing.");

            await AddUserAsync(users, OperatorUserName, "Operator", OperatorPassword, administrator.Name, mustChangePassword: false);
            await AddUserAsync(users, ViewerUserName, "Viewer", ViewerPassword, null, mustChangePassword: false);
            await AddUserAsync(users, LockoutUserName, "Lockout", LockoutPassword, null, mustChangePassword: false);
            await AddUserAsync(users, NewbieUserName, "Newbie", NewbiePassword, null, mustChangePassword: true);
            initialized = true;
        }
        finally
        {
            gate.Release();
        }
    }

    private static async Task AddUserAsync(
        UserManager<ApplicationUser> users,
        string userName,
        string displayName,
        string password,
        string? roleName,
        bool mustChangePassword)
    {
        var user = new ApplicationUser
        {
            UserName = userName,
            DisplayName = displayName,
            IsActive = true,
            MustChangePassword = mustChangePassword,
            LockoutEnabled = true,
            CreatedAt = DateTimeOffset.UtcNow
        };
        var created = await users.CreateAsync(user, password);
        if (!created.Succeeded)
        {
            throw new InvalidOperationException(string.Join(" ", created.Errors.Select(x => x.Description)));
        }

        if (roleName is { } name)
        {
            var assigned = await users.AddToRoleAsync(user, name);
            if (!assigned.Succeeded)
            {
                throw new InvalidOperationException(string.Join(" ", assigned.Errors.Select(x => x.Description)));
            }
        }
    }
}
