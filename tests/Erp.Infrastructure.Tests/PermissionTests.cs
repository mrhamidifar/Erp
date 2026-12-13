using Erp.Domain.Security;
using Erp.Infrastructure.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Erp.Infrastructure.Tests;

public class PermissionTests
{
    [Fact]
    public async Task Grants_match_only_segment_prefix_and_revoke_invalidates_cached_permissions()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new SecurityDbContext(SecurityDbContextOptions.Build(x => x.UseSqlite(connection)));
        await db.Database.EnsureCreatedAsync();
        var user = new ApplicationUser { Id = 1, UserName = "test", CreatedAt = DateTimeOffset.UtcNow };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        var role = await db.Roles.SingleAsync();
        db.UserRoles.Add(new ApplicationUserRole { UserId = user.Id, RoleId = role.Id });
        var before = long.Parse((await db.Settings.AsNoTracking().SingleAsync(x => x.Key == "PermissionVersion")).Value);
        await db.SaveChangesAsync();
        Assert.Equal(before + 1, long.Parse((await db.Settings.AsNoTracking().SingleAsync(x => x.Key == "PermissionVersion")).Value));
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = new PermissionService(db, cache);
        Assert.True(await service.HasAsync(user.Id, "security.users.user_list.main.view"));
        Assert.False(await service.HasAsync(user.Id, "securityx.users"));
        db.UserRoles.Remove(await db.UserRoles.SingleAsync());
        await db.SaveChangesAsync();
        Assert.False(await service.HasAsync(user.Id, "security.users.user_list.main.view"));
    }

    [Fact]
    public async Task Inactive_ancestors_and_users_deny_even_when_cache_is_warm()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new SecurityDbContext(SecurityDbContextOptions.Build(x => x.UseSqlite(connection)));
        await db.Database.EnsureCreatedAsync();
        var user = new ApplicationUser { Id = 1, UserName = "test" };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        db.UserRoles.Add(new ApplicationUserRole { UserId = user.Id, RoleId = (await db.Roles.SingleAsync()).Id });
        await db.SaveChangesAsync();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = new PermissionService(db, cache);
        const string key = "security.users.user_list.main.view";
        Assert.True(await service.HasAsync(user.Id, key));
        var ancestor = await db.PermissionNodes.SingleAsync(x => x.Key == "security.users");
        ancestor.IsActive = false;
        await db.SaveChangesAsync();
        Assert.False(await service.HasAsync(user.Id, key));
        ancestor.IsActive = true;
        await db.SaveChangesAsync();
        Assert.True(await service.HasAsync(user.Id, key));
        user.IsActive = false;
        await db.SaveChangesAsync();
        Assert.False(await service.HasAsync(user.Id, key));
    }
}