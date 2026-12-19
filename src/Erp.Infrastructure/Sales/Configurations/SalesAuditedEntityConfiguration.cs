using System.Linq.Expressions;
using Erp.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

using Erp.Domain.Common.Auditing;
namespace Erp.Infrastructure.Sales.Configurations;

/// <summary>
/// Shared ERP-052 audit mapping applied by every audited entity configuration in the sales model.
/// Extracted verbatim from the previous OnModelCreating loop: integer identity, audit-user foreign
/// keys (reference-only security.User mapping), UTC datetime2 conversions and the soft-delete filter.
/// </summary>
internal static class SalesAuditedEntityConfiguration
{
    private static readonly ValueConverter<DateTimeOffset, DateTime> UtcDateTimeConverter =
        new(v => v.UtcDateTime, v => new DateTimeOffset(DateTime.SpecifyKind(v, DateTimeKind.Utc)));

    private static readonly ValueConverter<DateTimeOffset?, DateTime?> NullableUtcDateTimeConverter =
        new(v => v.HasValue ? v.Value.UtcDateTime : null,
            v => v.HasValue ? new DateTimeOffset(DateTime.SpecifyKind(v.Value, DateTimeKind.Utc)) : null);

    public static void Apply<TEntity>(EntityTypeBuilder<TEntity> e, bool applyDeletedFilter = true)
        where TEntity : class, IAuditedEntity
    {
        e.Property("Id").ValueGeneratedOnAdd();
        foreach (var name in new[] { "CreatedBy", "ModifiedBy", "DeletedBy" })
        {
            e.HasOne(typeof(SalesAuditUser)).WithMany().HasForeignKey(name).OnDelete(DeleteBehavior.Restrict);
        }

        foreach (var name in new[] { "CreatedAt", "ModifiedAt", "DeletedAt" })
        {
            var property = e.Property(name);
            property.HasColumnType("datetime2");
            property.HasConversion(name == "CreatedAt" ? UtcDateTimeConverter : NullableUtcDateTimeConverter);
        }

        if (applyDeletedFilter)
        {
            var parameter = Expression.Parameter(typeof(TEntity), "e");
            var body = Expression.Equal(
                Expression.Property(parameter, "DeletedAt"),
                Expression.Constant(null, typeof(DateTimeOffset?)));
            e.HasQueryFilter(Expression.Lambda(body, parameter));
        }
    }
}