using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Erp.Infrastructure.Security;

/// <summary>
/// Lets `dotnet ef` build the security context from the class library without an executable host.
/// Only used at design time; migrations are applied by the host or by explicit tooling.
/// </summary>
public sealed class SecurityDbContextFactory : IDesignTimeDbContextFactory<SecurityDbContext>
{
    public SecurityDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("ERP_DESIGN_CONNECTION")
            ?? "Server=(localdb)\\MSSQLLocalDB;Database=Erp2;Trusted_Connection=True;TrustServerCertificate=True";
        var options = SecurityDbContextOptions.Build(builder =>
            builder.UseSqlServer(connection, sql => sql.MigrationsAssembly(typeof(SecurityDbContext).Assembly.FullName)));
        return new SecurityDbContext(options);
    }
}
