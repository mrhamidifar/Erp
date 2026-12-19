using Erp.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Erp.Domain.Common.Auditing;
namespace Erp.Infrastructure.Sales.Configurations;

public sealed class SalesOrderConfiguration : IEntityTypeConfiguration<SalesOrder>
{
    public void Configure(EntityTypeBuilder<SalesOrder> b)
    {
        b.ToTable("SalesOrder");
        b.Property(x => x.CustomerNumber).HasMaxLength(100);
        b.Property(x => x.CustomerName).HasMaxLength(500);
        b.Property(x => x.OrderNumber).HasMaxLength(50).IsRequired();
        b.Property(x => x.Notes).HasMaxLength(2000);
        b.HasIndex(x => x.OrderNumber).IsUnique();
        b.HasIndex(x => x.RahkaranProformaId).IsUnique().HasFilter("[RahkaranProformaId] IS NOT NULL");
        b.HasOne<SalesType>().WithMany().HasForeignKey(x => x.SalesTypeId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<OrderStatus>().WithMany().HasForeignKey(x => x.OrderStatusId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.Items).WithOne().HasForeignKey(x => x.SalesOrderId).OnDelete(DeleteBehavior.Cascade);
        SalesAuditedEntityConfiguration.Apply(b);
    }
}