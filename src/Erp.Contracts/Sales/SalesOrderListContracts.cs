namespace Erp.Contracts.Sales;

public sealed record SalesOrderListRequest(int Page = 1, int PageSize = 20, long? CustomerId = null, long? HeaderProductGroupId = null,
    string? OrderNumber = null, DateOnly? DateFrom = null, DateOnly? DateTo = null, string SortBy = "id", bool Descending = true);
public sealed record SalesOrderListRow(int Id, string OrderNumber, long CustomerId, string CustomerName, long? HeaderProductGroupId,
    DateOnly OrderDate, int OrderStatusId, decimal TotalQuantity);
public sealed record SalesOrderPage(IReadOnlyList<SalesOrderListRow> Items, int TotalCount, int Page, int PageSize);
