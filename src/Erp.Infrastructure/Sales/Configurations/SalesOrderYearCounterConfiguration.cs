using Erp.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Erp.Domain.Common.Auditing;
namespace Erp.Infrastructure.Sales.Configurations;

public sealed class SalesOrderYearCounterConfiguration : IEntityTypeConfiguration<SalesOrderYearCounter>
{
    public void Configure(EntityTypeBuilder<SalesOrderYearCounter> b)
    {
        b.ToTable("SalesOrderYearCounter",
            t => t.HasCheckConstraint("CK_SalesOrderYearCounter_LastValue", "[LastValue] >= 0 AND [LastValue] <= 9999"));
        b.HasIndex(x => x.PersianYear).IsUnique();
        SalesAuditedEntityConfiguration.Apply(b);
    }
}