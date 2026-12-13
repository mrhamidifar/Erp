using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp.Infrastructure.Sales.Configurations;

/// <summary>
/// Reference-only mapping: sales migrations must never create or seed security.User.
/// </summary>
public sealed class SalesAuditUserConfiguration : IEntityTypeConfiguration<SalesAuditUser>
{
    public void Configure(EntityTypeBuilder<SalesAuditUser> b) =>
        b.ToTable("User", "security", t => t.ExcludeFromMigrations());
}