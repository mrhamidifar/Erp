using Erp.Application.Security;
using Erp.Contracts.Security;
using Erp.Domain.Security;
using Erp.Infrastructure.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Erp.Infrastructure.Tests;

public sealed class SecurityAdminCollaboratorTests
{
    private sealed class FailOnAddedUserRoleInterceptor : SaveChangesInterceptor
    {
        public bool Enabled { get; set; } = true;

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            if (Enabled && eventData.Context is not null
                && eventData.Context.ChangeTracker.Entries<ApplicationUserRole>().Any(e => e.State == EntityState.Added))
            {
                throw new InvalidOperationException("simulated role-write failure");
            }

            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }
    }

    private sealed class Harness : IAsyncDisposable
    {
        private readonly SqliteConnection connection;
        private readonly ServiceProvider provider;
        private readonly IServiceScope scope;
        private readonly MemoryCache cache;

        private Harness(SqliteConnection connection, ServiceProvider provider, IServiceScope scope, FailOnAddedUserRoleInterceptor interceptor)
        {
            this.connection = connection;
            this.provider = provider;
            this.scope = scope;
            Interceptor = interceptor;
            cache = new MemoryCache(new MemoryCacheOptions());
            Db = scope.ServiceProvider.GetRequiredService<SecurityDbContext>();
            Users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            Roles = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
            var nodes = new PermissionNodeService(new PermissionNodeStore(Db));
            var settings = new SecuritySettings(Db, cache);
            Admin = new SecurityAdminService(
                new SecurityUserAdmin(Db, Users),
                new SecurityRoleAdmin(Db, Roles),
                new SecurityPermissionAdmin(Db, nodes),
                new SecuritySettingsAdmin(Db, settings),
                new SecurityAuditAdmin(Db));
            Nodes = nodes;
        }

        public FailOnAddedUserRoleInterceptor Interceptor { get; }
        public SecurityDbContext Db { get; }
        public UserManager<ApplicationUser> Users { get; }
        public RoleManager<ApplicationRole> Roles { get; }
        public SecurityAdminService Admin { get; }
        public PermissionNodeService Nodes { get; }

        public static async Task<Harness> CreateAsync()
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();
            var interceptor = new FailOnAddedUserRoleInterceptor();
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddDataProtection();
            services.AddDbContext<SecurityDbContext>(options => options
                .UseSqlite(connection)
                .AddInterceptors(interceptor)
                .ReplaceService<IModelCacheKeyFactory, SecurityModelCacheKeyFactory>());
            services.AddIdentityCore<ApplicationUser>(options =>
                {
                    options.Password.RequiredLength = 1;
                    options.Password.RequiredUniqueChars = 1;
                    options.Password.RequireDigit = false;
                    options.Password.RequireLowercase = false;
                    options.Password.RequireUppercase = false;
                    options.Password.RequireNonAlphanumeric = false;
                })
                .AddRoles<ApplicationRole>()
                .AddEntityFrameworkStores<SecurityDbContext>()
                .AddUserStore<AuditedUserStore>()
                .AddDefaultTokenProviders();
            var provider = services.BuildServiceProvider();
            var scope = provider.CreateScope();
            var harness = new Harness(connection, provider, scope, interceptor);
            await harness.Db.Database.EnsureCreatedAsync();
            return harness;
        }

        public async ValueTask DisposeAsync()
        {
            scope.Dispose();
            await provider.DisposeAsync();
            await connection.DisposeAsync();
            cache.Dispose();
        }
    }

    [Fact]
    public async Task User_update_rolls_back_display_name_when_role_assignment_fails_and_retry_commits_atomically()
    {
        await using var h = await Harness.CreateAsync();
        var role = await h.Admin.CreateRoleAsync(new RoleRequest("operator", "Operator"));
        var created = await h.Admin.CreateUserAsync(new CreateUserRequest("alice", "Alice", "Pass1", [], false));
        Assert.Equal("Alice", created.DisplayName);

        var failure = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            h.Admin.UpdateUserAsync(created.Id, new UpdateUserRequest("Changed Name", true, [role.Id])));
        Assert.Contains("simulated role-write failure", failure.Message);

        h.Db.ChangeTracker.Clear();
        var afterFailure = await h.Db.Users.AsNoTracking().SingleAsync(x => x.Id == created.Id);
        Assert.Equal("Alice", afterFailure.DisplayName);
        Assert.Empty(await h.Db.UserRoles.AsNoTracking().Where(x => x.UserId == created.Id).ToListAsync());

        h.Interceptor.Enabled = false;
        var updated = await h.Admin.UpdateUserAsync(created.Id, new UpdateUserRequest("Changed Name", true, [role.Id]));
        Assert.Equal("Changed Name", updated.DisplayName);
        Assert.Equal(["operator"], updated.Roles);
        h.Db.ChangeTracker.Clear();
        Assert.Equal("Changed Name", (await h.Db.Users.AsNoTracking().SingleAsync(x => x.Id == created.Id)).DisplayName);
        Assert.True(await h.Db.UserRoles.AsNoTracking().AnyAsync(x => x.UserId == created.Id && x.RoleId == role.Id));
    }

    [Fact]
    public async Task Node_update_rejects_blank_title_without_renaming_and_commits_valid_code_and_title_together()
    {
        await using var h = await Harness.CreateAsync();
        var root = await h.Nodes.CreateAsync(null, "custom", "Custom");
        h.Db.ChangeTracker.Clear();

        var invalid = await Assert.ThrowsAsync<ArgumentException>(() =>
            h.Admin.UpdateNodeAsync(root.Id, new UpdateNodeRequest("renamed", "   ")));
        Assert.Contains("Title is required", invalid.Message);

        h.Db.ChangeTracker.Clear();
        var unchanged = await h.Db.PermissionNodes.AsNoTracking().SingleAsync(x => x.Id == root.Id);
        Assert.Equal("custom", unchanged.Code);
        Assert.Equal("custom", unchanged.Key);
        Assert.Equal("Custom", unchanged.Title);

        var updated = await h.Admin.UpdateNodeAsync(root.Id, new UpdateNodeRequest("renamed", " Renamed "));
        Assert.Equal("renamed", updated.Code);
        Assert.Equal("renamed", updated.Key);
        Assert.Equal("Renamed", updated.Title);
        h.Db.ChangeTracker.Clear();
        var persisted = await h.Db.PermissionNodes.AsNoTracking().SingleAsync(x => x.Id == root.Id);
        Assert.Equal("renamed", persisted.Code);
        Assert.Equal("renamed", persisted.Key);
        Assert.Equal("Renamed", persisted.Title);
    }
}
