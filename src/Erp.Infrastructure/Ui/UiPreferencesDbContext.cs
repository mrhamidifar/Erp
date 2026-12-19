using Erp.Domain.Ui;
using Erp.Infrastructure.Common.Auditing;
using Microsoft.EntityFrameworkCore;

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
            b.ApplyConfiguration(new Configurations.UiAuditUserConfiguration());

        b.ApplyConfiguration(new Configurations.UserGridViewConfiguration(IsSqlServer));
        b.ApplyConfiguration(new Configurations.UserPinnedRecordConfiguration(IsSqlServer));
    }
}

public sealed class UiPreferencesDbContextFactory : Microsoft.EntityFrameworkCore.Design.IDesignTimeDbContextFactory<UiPreferencesDbContext>
{
    public UiPreferencesDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<UiPreferencesDbContext>()
        .UseSqlServer(Environment.GetEnvironmentVariable("ERP_DESIGN_CONNECTION")
            ?? "Server=(localdb)\\MSSQLLocalDB;Database=Erp2;Trusted_Connection=True;TrustServerCertificate=True",
            sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "ui")).Options);
}
