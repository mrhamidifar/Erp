using Erp.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp.Infrastructure.Security.Configurations;

public sealed class ApplicationUserConfiguration(bool isSqlServer) : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> e)
    {
        e.ToTable("User");
        e.Property(x => x.DisplayName).HasMaxLength(256);
        SecurityAuditedEntityConfiguration.Apply(e, isSqlServer);
    }
}

public sealed class ApplicationRoleConfiguration(bool isSqlServer) : IEntityTypeConfiguration<ApplicationRole>
{
    public void Configure(EntityTypeBuilder<ApplicationRole> e)
    {
        e.ToTable("Role");
        e.Property(x => x.Description).HasMaxLength(1000);
        SecurityAuditedEntityConfiguration.Apply(e, isSqlServer);
    }
}

public sealed class ApplicationUserRoleConfiguration(bool isSqlServer) : IEntityTypeConfiguration<ApplicationUserRole>
{
    public void Configure(EntityTypeBuilder<ApplicationUserRole> e)
    {
        e.ToTable("UserRole");
        SecurityAuditedEntityConfiguration.Apply(e, isSqlServer);
    }
}

public sealed class ApplicationUserClaimConfiguration(bool isSqlServer) : IEntityTypeConfiguration<ApplicationUserClaim>
{
    public void Configure(EntityTypeBuilder<ApplicationUserClaim> e)
    {
        e.ToTable("UserClaim");
        SecurityAuditedEntityConfiguration.Apply(e, isSqlServer);
    }
}

public sealed class ApplicationUserLoginConfiguration(bool isSqlServer) : IEntityTypeConfiguration<ApplicationUserLogin>
{
    public void Configure(EntityTypeBuilder<ApplicationUserLogin> e)
    {
        e.ToTable("UserLogin");
        SecurityAuditedEntityConfiguration.Apply(e, isSqlServer);
    }
}

public sealed class ApplicationUserTokenConfiguration(bool isSqlServer) : IEntityTypeConfiguration<ApplicationUserToken>
{
    public void Configure(EntityTypeBuilder<ApplicationUserToken> e)
    {
        e.ToTable("UserToken");
        SecurityAuditedEntityConfiguration.Apply(e, isSqlServer);
    }
}

public sealed class ApplicationRoleClaimConfiguration(bool isSqlServer) : IEntityTypeConfiguration<ApplicationRoleClaim>
{
    public void Configure(EntityTypeBuilder<ApplicationRoleClaim> e)
    {
        e.ToTable("RoleClaim");
        SecurityAuditedEntityConfiguration.Apply(e, isSqlServer);
    }
}
