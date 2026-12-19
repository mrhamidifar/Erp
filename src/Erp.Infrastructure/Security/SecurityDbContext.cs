using Erp.Domain.Security;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

using Erp.Domain.Common.Auditing;
using Erp.Infrastructure.Common.Auditing;
namespace Erp.Infrastructure.Security;

public sealed class SecurityDbContext(DbContextOptions<SecurityDbContext> options, SecurityAuditInterceptor? audit = null)
    : IdentityDbContext<ApplicationUser, ApplicationRole, int, ApplicationUserClaim, ApplicationUserRole, ApplicationUserLogin, ApplicationRoleClaim, ApplicationUserToken>(options)
{
    public int? AuditActorId => audit?.CurrentUserId;

    private bool IsSqlServer => Database.ProviderName?.Contains("SqlServer", StringComparison.OrdinalIgnoreCase) == true;

    /// <summary>
    /// The SQL Server and SQLite models differ (check constraints, filtered indexes), so every options
    /// builder must install <see cref="SecurityModelCacheKeyFactory"/>; use <see cref="SecurityDbContextOptions"/>
    /// instead of constructing <see cref="DbContextOptionsBuilder"/> directly.
    /// </summary>
    internal string ProviderKey => Database.ProviderName ?? "unknown";

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ChangeTracker.DetectChanges();
        if (!HasPermissionChanges())
        {
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        var ownsTransaction = Database.CurrentTransaction is null;
        using var transaction = ownsTransaction ? Database.BeginTransaction() : null;
        try
        {
            var count = base.SaveChanges(false);
            IncrementPermissionVersion();
            transaction?.Commit();
            if (acceptAllChangesOnSuccess)
            {
                ChangeTracker.AcceptAllChanges();
            }

            return count;
        }
        catch
        {
            transaction?.Rollback();
            throw;
        }
    }

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        ChangeTracker.DetectChanges();
        if (!HasPermissionChanges())
        {
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        var ownsTransaction = Database.CurrentTransaction is null;
        await using var transaction = ownsTransaction ? await Database.BeginTransactionAsync(cancellationToken) : null;
        try
        {
            var count = await base.SaveChangesAsync(false, cancellationToken);
            await IncrementPermissionVersionAsync(cancellationToken);
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }

            if (acceptAllChangesOnSuccess)
            {
                ChangeTracker.AcceptAllChanges();
            }

            return count;
        }
        catch
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }

            throw;
        }
    }

    private bool HasPermissionChanges() => ChangeTracker.Entries().Any(e =>
        e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted
        && e.Entity is PermissionNode or RolePermission or ApplicationUserRole or ApplicationRole or ApplicationUser);

    private string PermissionVersionSql => IsSqlServer
        ? "UPDATE [security].[SecuritySetting] SET [Value] = CAST(CAST([Value] AS bigint) + 1 AS varchar(30))  , [ModifiedAt] = {0}, [ModifiedBy] = {1} WHERE [Key] = 'PermissionVersion'"
        : "UPDATE \"SecuritySetting\" SET \"Value\" = CAST(CAST(\"Value\" AS integer) + 1 AS varchar(30)), \"ModifiedAt\" = {0}, \"ModifiedBy\" = {1} WHERE \"Key\" = 'PermissionVersion'";

    private object[] PermissionVersionAuditParameters => [IsSqlServer ? (object)DateTime.UtcNow : DateTimeOffset.UtcNow.UtcTicks, (object?)AuditActorId!];

    private void IncrementPermissionVersion()
    {
        if (Database.ExecuteSqlRaw(PermissionVersionSql, PermissionVersionAuditParameters) != 1)
        {
            throw new InvalidOperationException("The PermissionVersion security setting is missing.");
        }
    }

    private async Task IncrementPermissionVersionAsync(CancellationToken cancellationToken)
    {
        if (await Database.ExecuteSqlRawAsync(PermissionVersionSql, PermissionVersionAuditParameters, cancellationToken) != 1)
        {
            throw new InvalidOperationException("The PermissionVersion security setting is missing.");
        }
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.AddInterceptors(audit ?? new SecurityAuditInterceptor());
        base.OnConfiguring(optionsBuilder);
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.HasDefaultSchema("security");
        SecuritySeeds.Configure(b);

        b.ApplyConfiguration(new Security.Configurations.ApplicationUserConfiguration(IsSqlServer));
        b.ApplyConfiguration(new Security.Configurations.ApplicationRoleConfiguration(IsSqlServer));
        b.ApplyConfiguration(new Security.Configurations.ApplicationUserRoleConfiguration(IsSqlServer));
        b.ApplyConfiguration(new Security.Configurations.ApplicationUserClaimConfiguration(IsSqlServer));
        b.ApplyConfiguration(new Security.Configurations.ApplicationUserLoginConfiguration(IsSqlServer));
        b.ApplyConfiguration(new Security.Configurations.ApplicationUserTokenConfiguration(IsSqlServer));
        b.ApplyConfiguration(new Security.Configurations.ApplicationRoleClaimConfiguration(IsSqlServer));
        b.ApplyConfiguration(new Security.Configurations.NodeKindConfiguration(IsSqlServer));
        b.ApplyConfiguration(new Security.Configurations.ActionCatalogConfiguration(IsSqlServer));
        b.ApplyConfiguration(new Security.Configurations.PermissionNodeConfiguration(IsSqlServer));
        b.ApplyConfiguration(new Security.Configurations.RolePermissionConfiguration(IsSqlServer));
        b.ApplyConfiguration(new Security.Configurations.SecuritySettingConfiguration(IsSqlServer));
        b.ApplyConfiguration(new Security.Configurations.RefreshTokenConfiguration(IsSqlServer));
        b.ApplyConfiguration(new Security.Configurations.LoginAuditConfiguration(IsSqlServer));

        if (!IsSqlServer)
        {
            // Provider-bound mapping exception: SQLite stores DateTimeOffset as TEXT and cannot order/compare it
            // in SQL, so the test provider keeps UTC ticks (ordered, comparable) while SQL Server keeps native
            // datetimeoffset / datetime2 mappings from the entity configurations above.
            foreach (var property in b.Model.GetEntityTypes().SelectMany(x => x.GetProperties()))
            {
                if (property.ClrType == typeof(DateTimeOffset))
                {
                    property.SetValueConverter(new ValueConverter<DateTimeOffset, long>(
                        value => value.UtcTicks,
                        ticks => new DateTimeOffset(ticks, TimeSpan.Zero)));
                }
                else if (property.ClrType == typeof(DateTimeOffset?))
                {
                    property.SetValueConverter(new ValueConverter<DateTimeOffset?, long?>(
                        value => value.HasValue ? value.Value.UtcTicks : null,
                        ticks => ticks.HasValue ? new DateTimeOffset(ticks.Value, TimeSpan.Zero) : null));
                }
            }
        }
    }

    public DbSet<PermissionNode> PermissionNodes => Set<PermissionNode>();
    public DbSet<NodeKind> NodeKinds => Set<NodeKind>();
    public DbSet<ActionCatalog> Actions => Set<ActionCatalog>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<SecuritySetting> Settings => Set<SecuritySetting>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<LoginAudit> LoginAudits => Set<LoginAudit>();
}
