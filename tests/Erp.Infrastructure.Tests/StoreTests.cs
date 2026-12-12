using Erp.Infrastructure.Security;
using Erp.Domain.Security;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;

namespace Erp.Infrastructure.Tests;

public class StoreTests
{
    [Fact]
    public async Task Settings_cache_can_be_invalidated_and_permission_version_cannot_be_overwritten()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new SecurityDbContext(SecurityDbContextOptions.Build(x => x.UseSqlite(connection)));
        await db.Database.EnsureCreatedAsync();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var settings = new SecuritySettings(db, cache);
        Assert.Equal("15", await settings.GetAsync("AccessTokenMinutes"));
        await settings.SetAsync("AccessTokenMinutes", "20");
        Assert.Equal("20", await settings.GetAsync("AccessTokenMinutes"));
        settings.Invalidate();
        Assert.Equal("20", await settings.GetAsync("AccessTokenMinutes"));
        await Assert.ThrowsAsync<ArgumentException>(() => settings.SetAsync("PermissionVersion", "0"));
    }

    [Fact]
    public async Task Node_store_persists_transactional_subtree_rename()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new SecurityDbContext(SecurityDbContextOptions.Build(x => x.UseSqlite(connection)));
        await db.Database.EnsureCreatedAsync();
        var service = new Erp.Application.Security.PermissionNodeService(new PermissionNodeStore(db));
        var root = await service.CreateAsync(null, "custom", "Custom");
        var sub = await service.CreateAsync(root.Id, "users", "Users");
        var page = await service.CreateAsync(sub.Id, "list", "List");
        await service.RenameAsync(root.Id, "renamed");
        db.ChangeTracker.Clear();
        Assert.Equal("renamed.users.list", (await db.PermissionNodes.FindAsync(page.Id))!.Key);
        Assert.True(await db.PermissionNodes.AnyAsync(x => x.Key == "renamed.users.list.main"));
    }

    [Fact]
    public async Task Refresh_store_revokes_only_selected_user_family()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new SecurityDbContext(SecurityDbContextOptions.Build(x => x.UseSqlite(connection)));
        await db.Database.EnsureCreatedAsync();
        var user = new ApplicationUser { Id = Guid.NewGuid() };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        var store = new RefreshTokenStore(db);
        var family = Guid.NewGuid();
        await store.AddAsync(new RefreshToken { Id = Guid.NewGuid(), UserId = user.Id, FamilyId = family, TokenHash = "test-hash-only", CreatedAt = DateTimeOffset.UtcNow, ExpiresAt = DateTimeOffset.UtcNow.AddHours(8), AbsoluteExpiresAt = DateTimeOffset.UtcNow.AddDays(7) });
        await store.RevokeFamilyAsync(user.Id, family, DateTimeOffset.UtcNow);
        Assert.NotNull((await store.FindAsync("test-hash-only"))!.RevokedAt);
    }

    [Fact]
    public async Task Bootstrap_creates_active_admin_with_configured_password_once()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new SecurityDbContext(SecurityDbContextOptions.Build(x => x.UseSqlite(connection)));
        await db.Database.EnsureCreatedAsync();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [SecurityBootstrapper.PasswordConfigurationKey] = "Temp-Initial-Pass-1" })
            .Build();
        var bootstrap = new SecurityBootstrapper(db, configuration);
        await bootstrap.InitializeAsync(false);
        var admin = await db.Users.SingleAsync(x => x.UserName == SecurityBootstrapper.AdminUserName);
        Assert.True(admin.IsActive);
        Assert.True(admin.MustChangePassword);
        Assert.False(string.IsNullOrEmpty(admin.PasswordHash));
        Assert.True(await db.UserRoles.AnyAsync(x => x.UserId == admin.Id));
        await bootstrap.InitializeAsync(false);
        Assert.Equal(1, await db.Users.CountAsync());
    }

    [Fact]
    public async Task Bootstrap_without_configured_password_fails_clearly()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new SecurityDbContext(SecurityDbContextOptions.Build(x => x.UseSqlite(connection)));
        await db.Database.EnsureCreatedAsync();
        var bootstrap = new SecurityBootstrapper(db, new ConfigurationBuilder().Build());
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => bootstrap.InitializeAsync(false));
        Assert.Contains("Security:AdminInitialPassword", error.Message);
        Assert.Empty(await db.Users.ToListAsync());
    }
}