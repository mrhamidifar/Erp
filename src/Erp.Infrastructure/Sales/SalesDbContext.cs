using System.Linq.Expressions;
using Erp.Domain.Sales;
using Erp.Domain.Security;
using Erp.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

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
        b.Entity<SalesAuditUser>().ToTable("User", "security", t => t.ExcludeFromMigrations());
        b.Entity<SalesOrderYearCounter>(e =>
        {
            e.ToTable("SalesOrderYearCounter", t => t.HasCheckConstraint("CK_SalesOrderYearCounter_LastValue", "[LastValue] >= 0 AND [LastValue] <= 9999"));
            e.HasIndex(x => x.PersianYear).IsUnique();
        });
        b.Entity<SalesOrder>(e =>
        {
            e.ToTable("SalesOrder");
            e.Property(x => x.CustomerNumber).HasMaxLength(100);
            e.Property(x => x.CustomerName).HasMaxLength(500);
            e.Property(x => x.OrderNumber).HasMaxLength(50).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(2000);
            e.HasIndex(x => x.OrderNumber).IsUnique();
            e.HasIndex(x => x.RahkaranProformaId).IsUnique().HasFilter("[RahkaranProformaId] IS NOT NULL");
            e.HasOne<SalesType>().WithMany().HasForeignKey(x => x.SalesTypeId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<OrderStatus>().WithMany().HasForeignKey(x => x.OrderStatusId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Items).WithOne().HasForeignKey(x => x.SalesOrderId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<SalesOrderItem>(e =>
        {
            e.ToTable("SalesOrderItem", t => t.HasCheckConstraint("CK_SalesOrderItem_Quantity", "[Quantity] > 0"));
            e.Property(x => x.ItemNumber).HasMaxLength(11).IsUnicode(false);
            e.HasIndex(x => x.ItemNumber).IsUnique().HasFilter("[ItemNumber] IS NOT NULL");
            e.Property(x => x.ProductNumber).HasMaxLength(100);
            e.Property(x => x.ProductName).HasMaxLength(500);
            e.Property(x => x.Quantity).HasPrecision(18, 4);
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.HasOne<Unit>().WithMany().HasForeignKey(x => x.UnitId).OnDelete(DeleteBehavior.Restrict);
        });
        var epoch = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        b.Entity<SalesType>().HasData(new SalesType { Id = 1, Code = "standard", Title = "عادی", CreatedAt = epoch });
        b.Entity<Unit>().HasData(new Unit { Id = 1, Code = "piece", Title = "عدد", CreatedAt = epoch });
        b.Entity<OrderStatus>().HasData(new OrderStatus { Id = 1, Code = "registered", Title = "ثبت شده", CreatedAt = epoch });
        foreach (var type in new[] { typeof(SalesType), typeof(Unit), typeof(OrderStatus) })
        {
            var e = b.Entity(type);
            e.ToTable(type.Name);
            e.Property("Code").HasMaxLength(50).IsRequired();
            e.Property("Title").HasMaxLength(200).IsRequired();
            e.HasIndex("Code").IsUnique();
        }
        foreach (var type in b.Model.GetEntityTypes().Where(x => typeof(IAuditedEntity).IsAssignableFrom(x.ClrType)).ToList())
        {
            var e = b.Entity(type.ClrType);
            e.Property("Id").ValueGeneratedOnAdd();
            foreach (var name in new[] { "CreatedBy", "ModifiedBy", "DeletedBy" })
                e.HasOne(typeof(SalesAuditUser)).WithMany().HasForeignKey(name).OnDelete(DeleteBehavior.Restrict);
            foreach (var name in new[] { "CreatedAt", "ModifiedAt", "DeletedAt" })
            {
                var property = e.Property(name);
                property.HasColumnType("datetime2");
                if (name == "CreatedAt") property.HasConversion(new ValueConverter<DateTimeOffset, DateTime>(v => v.UtcDateTime, v => new DateTimeOffset(DateTime.SpecifyKind(v, DateTimeKind.Utc))));
                else property.HasConversion(new ValueConverter<DateTimeOffset?, DateTime?>(v => v.HasValue ? v.Value.UtcDateTime : null, v => v.HasValue ? new DateTimeOffset(DateTime.SpecifyKind(v.Value, DateTimeKind.Utc)) : null));
            }
            var parameter = Expression.Parameter(type.ClrType, "e");
            var body = Expression.Equal(Expression.Property(parameter, "DeletedAt"), Expression.Constant(null, typeof(DateTimeOffset?)));
            if (type.ClrType == typeof(SalesOrderItem))
            {
                // Hides children of a soft-deleted order even when queried independently.
                e.HasQueryFilter((Expression<Func<SalesOrderItem, bool>>)(item => item.DeletedAt == null && Orders.Any(order => order.Id == item.SalesOrderId)));
            }
            else e.HasQueryFilter(Expression.Lambda(body, parameter));
        }
    }
}

public sealed class SalesDbContextFactory : IDesignTimeDbContextFactory<SalesDbContext>
{
    public SalesDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<SalesDbContext>()
        .UseSqlServer(Environment.GetEnvironmentVariable("ERP_DESIGN_CONNECTION") ?? "Server=localhost;Database=Erp;Integrated Security=true;TrustServerCertificate=True",
            sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "sales")).Options);
}
