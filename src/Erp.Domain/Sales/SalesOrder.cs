using Erp.Domain.Security;

using Erp.Domain.Common.Auditing;
namespace Erp.Domain.Sales;

public sealed class SalesOrder : AuditedEntity
{
    public int Id { get; set; }
    public string OrderNumber { get; set; } = "";
    public long? HeaderProductGroupId { get; set; }
    public long? RahkaranProformaId { get; set; }
    public long CustomerId { get; set; }
    public string CustomerNumber { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public DateOnly OrderDate { get; set; }
    public int SalesTypeId { get; set; }
    public int OrderStatusId { get; set; }
    public string? Notes { get; set; }
    public List<SalesOrderItem> Items { get; set; } = [];
}

public sealed class SalesOrderItem : AuditedEntity
{
    public int Id { get; set; }
    public int SalesOrderId { get; set; }
    public string? ItemNumber { get; set; }
    public long ProductId { get; set; }
    public string ProductNumber { get; set; } = "";
    public string ProductName { get; set; } = "";
    public decimal Quantity { get; set; }
    public int UnitId { get; set; }
    public string? Notes { get; set; }
    /// <summary>آخرین روز مطلوب ارسال از کارخانه؛ تاریخ اختیاری (نه تاریخ رسیدن مشتری/تعهد قطعی/تاریخ تولید).</summary>
    public DateOnly? SalesRequestedShipByDate { get; set; }
    /// <summary>اقلام اولویت‌دار (بدون سطوح اولویت).</summary>
    public bool IsPriority { get; set; }

    public static SalesOrderItem Create(long productId, decimal quantity, int unitId, string? notes,
        DateOnly? salesRequestedShipByDate = null, bool isPriority = false)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(productId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(unitId);
        return new() { ProductId = productId, Quantity = quantity, UnitId = unitId, Notes = notes,
            SalesRequestedShipByDate = salesRequestedShipByDate, IsPriority = isPriority };
    }
}

public sealed class SalesType : AuditedEntity
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Title { get; set; } = "";
}

public sealed class Unit : AuditedEntity
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Title { get; set; } = "";
}

public sealed class OrderStatus : AuditedEntity
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Title { get; set; } = "";
}
