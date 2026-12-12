using Erp.Domain.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Erp.Infrastructure.Security;

public sealed class SecurityDbContext(DbContextOptions<SecurityDbContext> options)
    : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>(options)
{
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
        && e.Entity is PermissionNode or RolePermission or IdentityUserRole<Guid>);

    private string PermissionVersionSql => IsSqlServer
        ? "UPDATE [security].[SecuritySetting] SET [Value] = CAST(CAST([Value] AS bigint) + 1 AS varchar(30)) WHERE [Key] = 'PermissionVersion'"
        : "UPDATE \"SecuritySetting\" SET \"Value\" = CAST(CAST(\"Value\" AS integer) + 1 AS varchar(30)) WHERE \"Key\" = 'PermissionVersion'";

    private void IncrementPermissionVersion()
    {
        if (Database.ExecuteSqlRaw(PermissionVersionSql) != 1)
        {
            throw new InvalidOperationException("The PermissionVersion security setting is missing.");
        }
    }

    private async Task IncrementPermissionVersionAsync(CancellationToken cancellationToken)
    {
        if (await Database.ExecuteSqlRawAsync(PermissionVersionSql, cancellationToken) != 1)
        {
            throw new InvalidOperationException("The PermissionVersion security setting is missing.");
        }
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.HasDefaultSchema("security");
        SecuritySeeds.Configure(b);

        b.Entity<ApplicationUser>().ToTable("User");
        b.Entity<ApplicationUser>().Property(x => x.DisplayName).HasMaxLength(256);
        b.Entity<ApplicationRole>().ToTable("Role");
        b.Entity<ApplicationRole>().Property(x => x.Description).HasMaxLength(1000);
        b.Entity<IdentityUserRole<Guid>>().ToTable("UserRole");
        b.Entity<IdentityUserClaim<Guid>>().ToTable("UserClaim");
        b.Entity<IdentityUserLogin<Guid>>().ToTable("UserLogin");
        b.Entity<IdentityUserToken<Guid>>().ToTable("UserToken");
        b.Entity<IdentityRoleClaim<Guid>>().ToTable("RoleClaim");

        b.Entity<NodeKind>(e =>
        {
            e.ToTable("NodeKind");
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.Code).HasMaxLength(30);
            e.Property(x => x.Title).HasMaxLength(100);
            e.HasIndex(x => x.Code).IsUnique();
        });
        b.Entity<ActionCatalog>(e =>
        {
            e.ToTable("ActionCatalog");
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.Code).HasMaxLength(64);
            e.Property(x => x.Title).HasMaxLength(100);
            e.HasIndex(x => x.Code).IsUnique();
        });
        b.Entity<PermissionNode>(e =>
        {
            e.ToTable("PermissionNode", t =>
            {
                if (IsSqlServer)
                {
                    t.HasCheckConstraint("CK_PermissionNode_Code", "LEN([Code]) > 0 AND [Code] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^a-z0-9_]%'");
                    t.HasCheckConstraint("CK_PermissionNode_Depth", "[Depth] BETWEEN 1 AND 5 AND [NodeKindId] = [Depth] AND (([Depth] = 1 AND [ParentId] IS NULL) OR ([Depth] > 1 AND [ParentId] IS NOT NULL))");
                }
            });
            e.Property(x => x.Code).HasMaxLength(100);
            e.Property(x => x.Key).HasMaxLength(400).IsRequired();
            e.Property(x => x.Title).HasMaxLength(256);
            e.HasIndex(x => x.Key).IsUnique();
            e.HasIndex(x => new { x.ParentId, x.Code }).IsUnique().HasFilter("[ParentId] IS NOT NULL");
            e.HasIndex(x => x.Code).IsUnique().HasFilter("[ParentId] IS NULL").HasDatabaseName("UX_PermissionNode_RootCode");
            e.HasOne<PermissionNode>().WithMany().HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<NodeKind>().WithMany().HasForeignKey(x => x.NodeKindId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<RolePermission>(e =>
        {
            e.ToTable("RolePermission");
            e.HasKey(x => new { x.RoleId, x.NodeId });
            e.HasOne<ApplicationRole>().WithMany().HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<PermissionNode>().WithMany().HasForeignKey(x => x.NodeId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<SecuritySetting>(e =>
        {
            e.ToTable("SecuritySetting");
            e.HasKey(x => x.Key);
            e.Property(x => x.Key).HasMaxLength(100);
            e.Property(x => x.Value).HasMaxLength(1000);
            e.Property(x => x.Title).HasMaxLength(256);
        });
        b.Entity<RefreshToken>(e =>
        {
            e.ToTable("RefreshToken");
            e.Property(x => x.TokenHash).HasMaxLength(128);
            e.HasIndex(x => x.TokenHash).IsUnique();
            e.Property(x => x.ReplacedByTokenHash).HasMaxLength(128);
            e.Property(x => x.DeviceName).HasMaxLength(256);
            e.Property(x => x.UserAgent).HasMaxLength(1024);
            e.Property(x => x.Ip).HasMaxLength(64);
            e.HasIndex(x => new { x.UserId, x.FamilyId });
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<RefreshToken>().WithMany().HasForeignKey(x => x.ReplacedByTokenHash).HasPrincipalKey(x => x.TokenHash).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<LoginAudit>(e =>
        {
            e.ToTable("LoginAudit");
            e.Property(x => x.UserName).HasMaxLength(256);
            e.Property(x => x.Reason).HasMaxLength(256);
            e.Property(x => x.Ip).HasMaxLength(64);
            e.Property(x => x.UserAgent).HasMaxLength(1024);
            e.HasIndex(x => x.At);
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        if (!IsSqlServer)
        {
            // SQLite stores DateTimeOffset as TEXT and cannot order or compare it in SQL. The test provider
            // therefore keeps UTC ticks (ordered, comparable) while SQL Server keeps native datetimeoffset.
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
