using System.Reflection;
using Microsoft.EntityFrameworkCore;
namespace Erp.Infrastructure.Tests;
public class SecurityModelTests
{
    [Fact]
    public void Sql_server_model_uses_security_schema_stored_keys_and_safe_foreign_keys()
    {
        using var db = new Erp.Infrastructure.Security.SecurityDbContext(Erp.Infrastructure.Security.SecurityDbContextOptions.Build(x => x.UseSqlServer("Server=localhost;Database=ModelOnly;Integrated Security=true;TrustServerCertificate=true")));
        var model = db.Model;
        Assert.All(model.GetEntityTypes(), entity => Assert.Equal("security", entity.GetSchema()));
        var node = model.FindEntityType(typeof(Erp.Domain.Security.PermissionNode))!;
        Assert.Equal("PermissionNode", node.GetTableName());
        Assert.Equal(400, node.FindProperty("Key")!.GetMaxLength());
        Assert.Null(node.FindProperty("Key")!.GetComputedColumnSql());
        Assert.Contains(node.GetIndexes(), x => x.IsUnique && x.Properties.SingleOrDefault()?.Name == "Key");
        Assert.All(node.GetForeignKeys(), fk => Assert.Equal(Microsoft.EntityFrameworkCore.DeleteBehavior.Restrict, fk.DeleteBehavior));
        Assert.DoesNotContain(model.GetEntityTypes(), x => x.ClrType.Name == "UserPermission");
    }

    [Fact]
    public void Erp052_all_security_tables_have_integer_foreign_keys_and_six_audit_columns()
    {
        using var db = new Erp.Infrastructure.Security.SecurityDbContext(Erp.Infrastructure.Security.SecurityDbContextOptions.Build(x => x.UseSqlServer("Server=localhost;Database=ModelOnly;Integrated Security=true;TrustServerCertificate=true")));
        foreach (var entity in db.Model.GetEntityTypes())
        {
            Assert.All(entity.GetForeignKeys().SelectMany(x => x.Properties), p => Assert.Equal(typeof(int), Nullable.GetUnderlyingType(p.ClrType) ?? p.ClrType));
            foreach (var name in new[] { "CreatedBy", "CreatedAt", "ModifiedBy", "ModifiedAt", "DeletedBy", "DeletedAt" })
                Assert.NotNull(entity.FindProperty(name));
            Assert.Null(entity.FindProperty("IsDeleted"));
            var key = entity.FindPrimaryKey()!;
            if (key.Properties.Count == 1)
            {
                Assert.Equal(typeof(int), key.Properties[0].ClrType);
                Assert.Equal("IdentityColumn", key.Properties[0].FindAnnotation("SqlServer:ValueGenerationStrategy")?.Value?.ToString());
            }
        }
    }

    [Fact]
    public void Security_context_and_identity_are_present()
    {
        var assembly = Assembly.Load("Erp.Infrastructure");
        Assert.NotNull(assembly.GetType("Erp.Infrastructure.Security.SecurityDbContext"));
        Assert.NotNull(assembly.GetType("Erp.Infrastructure.Security.ApplicationUser"));
        Assert.NotNull(assembly.GetType("Erp.Infrastructure.Security.ApplicationRole"));
    }
}