using Microsoft.EntityFrameworkCore;
using Erp.Domain.Common.Auditing;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Erp.Infrastructure.Ui.Configurations;

/// <summary>Shared audit mapping for UI preference entities (ERP-052: int identity, audit columns, UTC datetime2 and soft-delete filter).</summary>
internal static class UiAuditedEntityConfiguration
{
    private static readonly ValueConverter<DateTimeOffset, DateTime> CreatedConverter =
        new(v => v.UtcDateTime, v => new DateTimeOffset(DateTime.SpecifyKind(v, DateTimeKind.Utc)));

    private static readonly ValueConverter<DateTimeOffset?, DateTime?> NullableConverter =
        new(v => v.HasValue ? v.Value.UtcDateTime : null,
            v => v.HasValue ? new DateTimeOffset(DateTime.SpecifyKind(v.Value, DateTimeKind.Utc)) : null);

    public static void Apply<TEntity>(EntityTypeBuilder<TEntity> e, bool isSqlServer) where TEntity : class, IAuditedEntity
    {
        e.Property("Id").ValueGeneratedOnAdd();
        if (isSqlServer)
        {
            foreach (var name in new[] { "CreatedBy", "ModifiedBy", "DeletedBy" })
                e.HasOne(typeof(UiAuditUser)).WithMany().HasForeignKey(name).OnDelete(DeleteBehavior.Restrict);
        }

        var createdAt = e.Property("CreatedAt");
        if (isSqlServer) createdAt.HasColumnType("datetime2");
        createdAt.HasConversion(CreatedConverter);
        foreach (var name in new[] { "ModifiedAt", "DeletedAt" })
        {
            var property = e.Property(name);
            if (isSqlServer) property.HasColumnType("datetime2");
            property.HasConversion(NullableConverter);
        }

        var parameter = System.Linq.Expressions.Expression.Parameter(typeof(TEntity), "e");
        e.HasQueryFilter(System.Linq.Expressions.Expression.Lambda(
            System.Linq.Expressions.Expression.Equal(
                System.Linq.Expressions.Expression.Property(parameter, "DeletedAt"),
                System.Linq.Expressions.Expression.Constant(null, typeof(DateTimeOffset?))), parameter));
    }
}
