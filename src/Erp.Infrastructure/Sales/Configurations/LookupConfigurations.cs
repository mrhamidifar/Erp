using Erp.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Erp.Domain.Common.Auditing;
namespace Erp.Infrastructure.Sales.Configurations;

public sealed class SalesTypeConfiguration : IEntityTypeConfiguration<SalesType>
{
    public void Configure(EntityTypeBuilder<SalesType> b)
    {
        b.ToTable("SalesType");
        b.Property(x => x.Code).HasMaxLength(50).IsRequired();
        b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        b.HasIndex(x => x.Code).IsUnique();
        b.HasData(new SalesType
        {
            Id = 1,
            Code = "standard",
            Title = "عادی",
            CreatedAt = SalesSeeds.Epoch,
        });
        SalesAuditedEntityConfiguration.Apply(b);
    }
}

public sealed class UnitConfiguration : IEntityTypeConfiguration<Unit>
{
    public void Configure(EntityTypeBuilder<Unit> b)
    {
        b.ToTable("Unit");
        b.Property(x => x.Code).HasMaxLength(50).IsRequired();
        b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        b.HasIndex(x => x.Code).IsUnique();
        b.HasData(new Unit
        {
            Id = 1,
            Code = "piece",
            Title = "عدد",
            CreatedAt = SalesSeeds.Epoch,
        });
        SalesAuditedEntityConfiguration.Apply(b);
    }
}

public sealed class OrderStatusConfiguration : IEntityTypeConfiguration<OrderStatus>
{
    public void Configure(EntityTypeBuilder<OrderStatus> b)
    {
        b.ToTable("OrderStatus");
        b.Property(x => x.Code).HasMaxLength(50).IsRequired();
        b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        b.HasIndex(x => x.Code).IsUnique();
        b.HasData(new OrderStatus
        {
            Id = 1,
            Code = "registered",
            Title = "ثبت شده",
            CreatedAt = SalesSeeds.Epoch,
        });
        SalesAuditedEntityConfiguration.Apply(b);
    }
}