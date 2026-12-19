using Erp.Domain.Security;
using Erp.Domain.Ui;
using Erp.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Erp.Infrastructure.Ui;

/// <summary>Reference-only mapping: UI preference migrations must never create or seed security.User.</summary>
public sealed class UiAuditUser { public int Id { get; set; } }

public sealed class UiPreferencesDbContext(DbContextOptions<UiPreferencesDbContext> options, SecurityAuditInterceptor? audit = null) : DbContext(options)
{
    public DbSet<UserGridView> UserGridViews => Set<UserGridView>();
    public DbSet<UserPinnedRecord> UserPinnedRecords => Set<UserPinnedRecord>();

    private bool IsSqlServer => Database.ProviderName?.Contains("SqlServer", StringComparison.OrdinalIgnoreCase) == true;

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) =>
        optionsBuilder.AddInterceptors(audit ?? new SecurityAuditInterceptor());

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema("ui");
        if (IsSqlServer)
            b.Entity<UiAuditUser>().ToTable("User", "security", t => t.ExcludeFromMigrations());

        b.Entity<UserGridView>(e =>
        {
            e.ToTable("UserGridView");
            e.Property(x => x.GridKey).HasMaxLength(100).IsRequired();
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.HiddenColumnsJson).HasMaxLength(4000).IsRequired();
            e.Property(x => x.ColumnOrderJson).HasMaxLength(4000).IsRequired();
            e.Property(x => x.SortProperty).HasMaxLength(100);
            e.Property(x => x.FiltersJson).HasMaxLength(4000);
            e.HasIndex(x => new { x.UserId, x.GridKey, x.Name }).IsUnique().HasFilter("[DeletedAt] IS NULL");
            ApplyAudit(e);
            if (IsSqlServer) e.HasOne<UiAuditUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<UserPinnedRecord>(e =>
        {
            e.ToTable("UserPinnedRecord");
            e.Property(x => x.RecordType).HasMaxLength(50).IsRequired();
            e.Property(x => x.Title).HasMaxLength(256).IsRequired();
            e.Property(x => x.Subtitle).HasMaxLength(256);
            e.HasIndex(x => new { x.UserId, x.RecordType, x.RecordId }).IsUnique().HasFilter("[DeletedAt] IS NULL");
            ApplyAudit(e);
            if (IsSqlServer) e.HasOne<UiAuditUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    private void ApplyAudit<TEntity>(EntityTypeBuilder<TEntity> e) where TEntity : class, IAuditedEntity
    {
        e.Property("Id").ValueGeneratedOnAdd();
        if (IsSqlServer)
        {
            foreach (var name in new[] { "CreatedBy", "ModifiedBy", "DeletedBy" })
                e.HasOne(typeof(UiAuditUser)).WithMany().HasForeignKey(name).OnDelete(DeleteBehavior.Restrict);
        }

        var createdConverter = new ValueConverter<DateTimeOffset, DateTime>(
            v => v.UtcDateTime,
            v => new DateTimeOffset(DateTime.SpecifyKind(v, DateTimeKind.Utc)));
        var nullableConverter = new ValueConverter<DateTimeOffset?, DateTime?>(
            v => v.HasValue ? v.Value.UtcDateTime : null,
            v => v.HasValue ? new DateTimeOffset(DateTime.SpecifyKind(v.Value, DateTimeKind.Utc)) : null);

        var createdAt = e.Property("CreatedAt");
        if (IsSqlServer) createdAt.HasColumnType("datetime2");
        createdAt.HasConversion(createdConverter);
        foreach (var name in new[] { "ModifiedAt", "DeletedAt" })
        {
            var property = e.Property(name);
            if (IsSqlServer) property.HasColumnType("datetime2");
            property.HasConversion(nullableConverter);
        }

        var parameter = System.Linq.Expressions.Expression.Parameter(typeof(TEntity), "e");
        e.HasQueryFilter(System.Linq.Expressions.Expression.Lambda(
            System.Linq.Expressions.Expression.Equal(
                System.Linq.Expressions.Expression.Property(parameter, "DeletedAt"),
                System.Linq.Expressions.Expression.Constant(null, typeof(DateTimeOffset?))), parameter));
    }
}

public sealed class UiPreferencesDbContextFactory : Microsoft.EntityFrameworkCore.Design.IDesignTimeDbContextFactory<UiPreferencesDbContext>
{
    public UiPreferencesDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<UiPreferencesDbContext>()
        .UseSqlServer(Environment.GetEnvironmentVariable("ERP_DESIGN_CONNECTION")
            ?? "Server=(localdb)\\MSSQLLocalDB;Database=Erp2;Trusted_Connection=True;TrustServerCertificate=True",
            sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "ui")).Options);
}
