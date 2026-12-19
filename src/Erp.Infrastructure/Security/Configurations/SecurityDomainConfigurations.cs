using Erp.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp.Infrastructure.Security.Configurations;

public sealed class NodeKindConfiguration(bool isSqlServer) : IEntityTypeConfiguration<NodeKind>
{
    public void Configure(EntityTypeBuilder<NodeKind> e)
    {
        e.ToTable("NodeKind");
        e.Property(x => x.Id).ValueGeneratedOnAdd();
        e.Property(x => x.Code).HasMaxLength(30);
        e.Property(x => x.Title).HasMaxLength(100);
        e.HasIndex(x => x.Code).IsUnique();
        SecurityAuditedEntityConfiguration.Apply(e, isSqlServer);
    }
}

public sealed class ActionCatalogConfiguration(bool isSqlServer) : IEntityTypeConfiguration<ActionCatalog>
{
    public void Configure(EntityTypeBuilder<ActionCatalog> e)
    {
        e.ToTable("ActionCatalog");
        e.Property(x => x.Id).ValueGeneratedOnAdd();
        e.Property(x => x.Code).HasMaxLength(64);
        e.Property(x => x.Title).HasMaxLength(100);
        e.HasIndex(x => x.Code).IsUnique();
        SecurityAuditedEntityConfiguration.Apply(e, isSqlServer);
    }
}

public sealed class PermissionNodeConfiguration(bool isSqlServer) : IEntityTypeConfiguration<PermissionNode>
{
    public void Configure(EntityTypeBuilder<PermissionNode> e)
    {
        e.ToTable("PermissionNode", t =>
        {
            if (isSqlServer)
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
        SecurityAuditedEntityConfiguration.Apply(e, isSqlServer);
    }
}

public sealed class RolePermissionConfiguration(bool isSqlServer) : IEntityTypeConfiguration<RolePermission>
{
    public void Configure(EntityTypeBuilder<RolePermission> e)
    {
        e.ToTable("RolePermission");
        e.HasKey(x => x.Id);
        e.HasIndex(x => new { x.RoleId, x.NodeId }).IsUnique().HasFilter("[DeletedAt] IS NULL");
        e.HasOne<ApplicationRole>().WithMany().HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<PermissionNode>().WithMany().HasForeignKey(x => x.NodeId).OnDelete(DeleteBehavior.Restrict);
        SecurityAuditedEntityConfiguration.Apply(e, isSqlServer);
    }
}

public sealed class SecuritySettingConfiguration(bool isSqlServer) : IEntityTypeConfiguration<SecuritySetting>
{
    public void Configure(EntityTypeBuilder<SecuritySetting> e)
    {
        e.ToTable("SecuritySetting");
        e.HasKey(x => x.Id);
        e.HasIndex(x => x.Key).IsUnique();
        e.Property(x => x.Key).HasMaxLength(100);
        e.Property(x => x.Value).HasMaxLength(1000);
        e.Property(x => x.Title).HasMaxLength(256);
        SecurityAuditedEntityConfiguration.Apply(e, isSqlServer);
    }
}

public sealed class RefreshTokenConfiguration(bool isSqlServer) : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> e)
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
        e.HasOne<RefreshToken>().WithMany().HasForeignKey(x => x.ReplacedByTokenId).OnDelete(DeleteBehavior.Restrict);
        // Refresh history must remain visible to replay detection / investigation.
        SecurityAuditedEntityConfiguration.Apply(e, isSqlServer, applyDeletedFilter: false);
    }
}

public sealed class LoginAuditConfiguration(bool isSqlServer) : IEntityTypeConfiguration<LoginAudit>
{
    public void Configure(EntityTypeBuilder<LoginAudit> e)
    {
        e.ToTable("LoginAudit");
        e.Property(x => x.UserName).HasMaxLength(256);
        e.Property(x => x.Reason).HasMaxLength(256);
        e.Property(x => x.Ip).HasMaxLength(64);
        e.Property(x => x.UserAgent).HasMaxLength(1024);
        e.HasIndex(x => x.At);
        e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        // Login evidence must remain visible to investigation.
        SecurityAuditedEntityConfiguration.Apply(e, isSqlServer, applyDeletedFilter: false);
    }
}
