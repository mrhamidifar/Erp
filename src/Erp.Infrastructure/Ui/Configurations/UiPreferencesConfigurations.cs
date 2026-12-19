using Erp.Domain.Ui;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp.Infrastructure.Ui.Configurations;

/// <summary>Reference-only mapping: UI preference migrations must never create or seed security.User.</summary>
public sealed class UiAuditUserConfiguration : IEntityTypeConfiguration<UiAuditUser>
{
    public void Configure(EntityTypeBuilder<UiAuditUser> b) =>
        b.ToTable("User", "security", t => t.ExcludeFromMigrations());
}

public sealed class UserGridViewConfiguration(bool isSqlServer) : IEntityTypeConfiguration<UserGridView>
{
    public void Configure(EntityTypeBuilder<UserGridView> e)
    {
        e.ToTable("UserGridView");
        e.Property(x => x.GridKey).HasMaxLength(100).IsRequired();
        e.Property(x => x.Name).HasMaxLength(100).IsRequired();
        e.Property(x => x.HiddenColumnsJson).HasMaxLength(4000).IsRequired();
        e.Property(x => x.ColumnOrderJson).HasMaxLength(4000).IsRequired();
        e.Property(x => x.SortProperty).HasMaxLength(100);
        e.Property(x => x.FiltersJson).HasMaxLength(4000);
        e.HasIndex(x => new { x.UserId, x.GridKey, x.Name }).IsUnique().HasFilter("[DeletedAt] IS NULL");
        UiAuditedEntityConfiguration.Apply(e, isSqlServer);
        if (isSqlServer) e.HasOne<UiAuditUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class UserPinnedRecordConfiguration(bool isSqlServer) : IEntityTypeConfiguration<UserPinnedRecord>
{
    public void Configure(EntityTypeBuilder<UserPinnedRecord> e)
    {
        e.ToTable("UserPinnedRecord");
        e.Property(x => x.RecordType).HasMaxLength(50).IsRequired();
        e.Property(x => x.Title).HasMaxLength(256).IsRequired();
        e.Property(x => x.Subtitle).HasMaxLength(256);
        e.HasIndex(x => new { x.UserId, x.RecordType, x.RecordId }).IsUnique().HasFilter("[DeletedAt] IS NULL");
        UiAuditedEntityConfiguration.Apply(e, isSqlServer);
        if (isSqlServer) e.HasOne<UiAuditUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}
