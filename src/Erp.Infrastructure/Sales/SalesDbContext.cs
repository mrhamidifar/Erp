using Erp.Domain.Sales;
using Erp.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

using Erp.Infrastructure.Common.Auditing;
namespace Erp.Infrastructure.Sales;

// Reference-only mapping: sales migrations must never create or seed security.User.
public sealed class SalesAuditUser { public int Id { get; set; } }

public sealed class SalesDbContext(DbContextOptions<SalesDbContext> options, SecurityAuditInterceptor? audit = null) : DbContext(options)
{
    public DbSet<SalesOrderYearCounter> YearCounters => Set<SalesOrderYearCounter>();
    public DbSet<SalesOrder> Orders => Set<SalesOrder>();
    public DbSet<SalesOrderItem> Items => Set<SalesOrderItem>();
    public DbSet<SalesType> SalesTypes => Set<SalesType>();
    public DbSet<Unit> Units => Set<Unit>();
    public DbSet<OrderStatus> Statuses => Set<OrderStatus>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) => optionsBuilder.AddInterceptors(audit ?? new SecurityAuditInterceptor());

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema("sales");
        b.ApplyConfigurationsFromAssembly(typeof(SalesDbContext).Assembly,
            t => t.Namespace?.StartsWith("Erp.Infrastructure.Sales.Configurations", StringComparison.Ordinal) == true);
        // Context-bound composite filter: parameterless IEntityTypeConfiguration classes cannot
        // reference this context's DbSet<SalesOrder>, so the parent-visibility half of the item
        // soft-delete filter stays here (behavior unchanged from the original OnModelCreating).
        b.Entity<SalesOrderItem>().HasQueryFilter(
            item => item.DeletedAt == null && Orders.Any(order => order.Id == item.SalesOrderId));
    }
}

public sealed class SalesDbContextFactory : IDesignTimeDbContextFactory<SalesDbContext>
{
    public SalesDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<SalesDbContext>()
        .UseSqlServer(Environment.GetEnvironmentVariable("ERP_DESIGN_CONNECTION") ?? "Server=localhost;Database=Erp;Integrated Security=true;TrustServerCertificate=True",
            sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "sales")).Options);
}