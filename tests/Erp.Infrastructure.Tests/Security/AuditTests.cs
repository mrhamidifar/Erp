using System.Security.Claims;
using Erp.Domain.Security;
using Erp.Infrastructure.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

using Erp.Infrastructure.Common.Auditing;
namespace Erp.Infrastructure.Tests;

public class AuditTests
{
    [Fact]
    public async Task Audit_stamps_current_actor_preserves_creation_and_soft_deletes_business_rows()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var http = new HttpContextAccessor { HttpContext = new DefaultHttpContext() };
        await using var db = new SecurityDbContext(SecurityDbContextOptions.Build(x => x.UseSqlite(connection)), new SecurityAuditInterceptor(http));
        await db.Database.EnsureCreatedAsync();
        var actor = new ApplicationUser { UserName = "actor" };
        db.Users.Add(actor);
        await db.SaveChangesAsync();
        Assert.Null(actor.CreatedBy);
        http.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", actor.Id.ToString())], "test"));
        var node = new PermissionNode { Code = "custom", Key = "custom", Title = "Custom", Depth = 1, NodeKindId = 1 };
        db.PermissionNodes.Add(node);
        await db.SaveChangesAsync();
        var created = node.CreatedAt;
        Assert.Equal(actor.Id, node.CreatedBy);
        Assert.Equal(TimeSpan.Zero, created.Offset);
        node.Title = "Changed";
        node.CreatedBy = null;
        node.CreatedAt = DateTimeOffset.MinValue;
        await db.SaveChangesAsync();
        db.Entry(node).Reload();
        Assert.Equal(created, node.CreatedAt);
        Assert.Equal(actor.Id, node.CreatedBy);
        Assert.Equal(actor.Id, node.ModifiedBy);
        db.Remove(node);
        db.SaveChanges();
        db.ChangeTracker.Clear();
        Assert.False(await db.PermissionNodes.AnyAsync(x => x.Id == node.Id));
        var tombstone = await db.PermissionNodes.IgnoreQueryFilters().SingleAsync(x => x.Id == node.Id);
        Assert.Equal(actor.Id, tombstone.DeletedBy);
        Assert.NotNull(tombstone.DeletedAt);
    }

    [Fact]
    public async Task Login_evidence_cannot_be_modified_or_deleted()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new SecurityDbContext(SecurityDbContextOptions.Build(x => x.UseSqlite(connection)));
        await db.Database.EnsureCreatedAsync();
        var evidence = new LoginAudit { UserName = "unknown", At = DateTimeOffset.UtcNow };
        db.LoginAudits.Add(evidence);
        await db.SaveChangesAsync();
        evidence.Reason = "rewrite";
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
        db.Entry(evidence).State = EntityState.Unchanged;
        db.Remove(evidence);
        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }

    [Fact]
    public async Task Deleted_permission_ancestor_denies_descendants_and_deleted_roles_deny_grants()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new SecurityDbContext(SecurityDbContextOptions.Build(x => x.UseSqlite(connection)));
        await db.Database.EnsureCreatedAsync();
        var user = new ApplicationUser { UserName = "test" };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        db.UserRoles.Add(new ApplicationUserRole { UserId = user.Id, RoleId = 1 });
        await db.SaveChangesAsync();
        using var cache = new Microsoft.Extensions.Caching.Memory.MemoryCache(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions());
        var permissions = new PermissionService(db, cache);
        const string key = "security.users.user_list.main.view";
        Assert.True(await permissions.HasAsync(user.Id, key));
        db.Remove(await db.PermissionNodes.SingleAsync(x => x.Key == "security.users"));
        await db.SaveChangesAsync();
        Assert.False(await permissions.HasAsync(user.Id, key));
        db.Remove(await db.Roles.SingleAsync());
        await db.SaveChangesAsync();
        Assert.Empty(await permissions.ListGrantedKeysAsync(user.Id));
    }
}
