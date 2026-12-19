using System.Linq.Expressions;
using Erp.Domain.Common.Auditing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Erp.Infrastructure.Security.Configurations;

/// <summary>
/// Shared ERP-052 audit mapping for the security model (also applied to Identity entities):
/// audit-user foreign keys, UTC datetime2 conversions on SQL Server, soft-delete filter and identity generation.
/// </summary>
internal static class SecurityAuditedEntityConfiguration
{
    private static readonly ValueConverter<DateTimeOffset, DateTime> UtcDateTimeConverter =
        new(v => v.UtcDateTime, v => new DateTimeOffset(DateTime.SpecifyKind(v, DateTimeKind.Utc)));

    private static readonly ValueConverter<DateTimeOffset?, DateTime?> NullableUtcDateTimeConverter =
        new(v => v.HasValue ? v.Value.UtcDateTime : null,
            v => v.HasValue ? new DateTimeOffset(DateTime.SpecifyKind(v.Value, DateTimeKind.Utc)) : null);

    public static void Apply<TEntity>(EntityTypeBuilder<TEntity> e, bool isSqlServer, bool applyDeletedFilter = true)
        where TEntity : class, IAuditedEntity
    {
        foreach (var name in new[] { "CreatedBy", "ModifiedBy", "DeletedBy" })
            e.HasOne(typeof(ApplicationUser)).WithMany().HasForeignKey(name).OnDelete(DeleteBehavior.Restrict);

        if (isSqlServer)
        {
            foreach (var name in new[] { "CreatedAt", "ModifiedAt", "DeletedAt" })
            {
                var property = e.Property(name);
                property.HasColumnType("datetime2");
                property.HasConversion(name == "CreatedAt" ? UtcDateTimeConverter : NullableUtcDateTimeConverter);
            }
        }

        if (applyDeletedFilter)
        {
            var parameter = Expression.Parameter(typeof(TEntity), "e");
            e.HasQueryFilter(Expression.Lambda(
                Expression.Equal(Expression.Property(parameter, "DeletedAt"), Expression.Constant(null, typeof(DateTimeOffset?))), parameter));
        }

        var key = e.Metadata.FindPrimaryKey();
        if (key is { Properties.Count: 1 })
            e.Property(key.Properties[0].Name).ValueGeneratedOnAdd();
    }
}
