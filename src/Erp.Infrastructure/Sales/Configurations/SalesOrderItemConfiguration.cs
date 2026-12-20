using Erp.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Erp.Domain.Common.Auditing;
namespace Erp.Infrastructure.Sales.Configurations;

public sealed class SalesOrderItemConfiguration : IEntityTypeConfiguration<SalesOrderItem>
{
    public void Configure(EntityTypeBuilder<SalesOrderItem> b)
    {
        b.ToTable("SalesOrderItem",
            t => t.HasCheckConstraint("CK_SalesOrderItem_Quantity", "[Quantity] > 0"));
        b.Property(x => x.ItemNumber).HasMaxLength(11).IsUnicode(false);
        b.HasIndex(x => x.ItemNumber).IsUnique().HasFilter("[ItemNumber] IS NOT NULL");
        b.Property(x => x.ProductNumber).HasMaxLength(100);
        b.Property(x => x.ProductName).HasMaxLength(500);
        b.Property(x => x.Quantity).HasPrecision(18, 4);
        b.Property(x => x.Notes).HasMaxLength(1000);
        b.Property(x => x.SalesRequestedShipByDate).HasColumnType("date");
        b.Property(x => x.IsPriority).HasDefaultValue(false).IsRequired();
        b.HasOne<Unit>().WithMany().HasForeignKey(x => x.UnitId).OnDelete(DeleteBehavior.Restrict);
        // The soft-delete filter is deliberately not applied here: items of a soft-deleted order
        // must stay hidden even when queried independently, which requires the parent set. That
        // composite filter is context-bound and is applied once in SalesDbContext.OnModelCreating.
        SalesAuditedEntityConfiguration.Apply(b, applyDeletedFilter: false);
    }
}