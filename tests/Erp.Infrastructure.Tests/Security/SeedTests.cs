using Erp.Infrastructure.Security;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Erp.Infrastructure.Tests;

public class SeedTests
{
    [Fact]
    public async Task Catalog_tree_and_settings_are_seeded_without_credentials()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new SecurityDbContext(SecurityDbContextOptions.Build(x => x.UseSqlite(connection)));
        await db.Database.EnsureCreatedAsync();
        Assert.Equal(5, await db.NodeKinds.CountAsync());
        Assert.Equal(12, await db.Actions.CountAsync());
        Assert.Equal("15", (await db.Settings.SingleAsync(x => x.Key == "AccessTokenMinutes"))!.Value);
        Assert.Equal(22, await db.PermissionNodes.CountAsync(x => x.Depth == 5));
        Assert.True(await db.PermissionNodes.AnyAsync(x => x.Key == "security.roles.role_permissions.tree.edit"));
        Assert.Empty(await db.Users.ToListAsync());
    }
}