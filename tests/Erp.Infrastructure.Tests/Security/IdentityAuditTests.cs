using Erp.Infrastructure.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Erp.Infrastructure.Tests;

public class IdentityAuditTests
{
    [Fact]
    public async Task Removing_and_readding_identity_membership_restores_composite_row()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<SecurityDbContext>(o => o.UseSqlite(connection).ReplaceService<Microsoft.EntityFrameworkCore.Infrastructure.IModelCacheKeyFactory, SecurityModelCacheKeyFactory>());
        services.AddIdentityCore<ApplicationUser>().AddRoles<ApplicationRole>().AddEntityFrameworkStores<SecurityDbContext>().AddUserStore<AuditedUserStore>();
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SecurityDbContext>();
        await db.Database.EnsureCreatedAsync();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = new ApplicationUser { UserName = "member" };
        Assert.True((await users.CreateAsync(user)).Succeeded);
        Assert.True((await users.AddToRoleAsync(user, "administrator")).Succeeded);
        Assert.True((await users.RemoveFromRoleAsync(user, "administrator")).Succeeded);
        Assert.False(await users.IsInRoleAsync(user, "administrator"));
        Assert.True((await users.AddToRoleAsync(user, "administrator")).Succeeded);
        Assert.True(await users.IsInRoleAsync(user, "administrator"));
        Assert.Single(await db.UserRoles.IgnoreQueryFilters().ToListAsync());
    }
}
