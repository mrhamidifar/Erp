namespace Erp.Contracts.Sales;

public sealed record SalesOrderListRequest(int Page = 1, int PageSize = 20, long? CustomerId = null, long? HeaderProductGroupId = null,
    string? OrderNumber = null, DateOnly? DateFrom = null, DateOnly? DateTo = null, string SortBy = "id", bool Descending = true)
{
    /// <summary>Typed allowlisted column filters: field:op:value[|value2];field:op:value… (all AND).</summary>
    public string? Filters { get; init; }
}
public sealed record SalesOrderListRow(int Id, string OrderNumber, long CustomerId, string CustomerName, long? HeaderProductGroupId,
    DateOnly OrderDate, int OrderStatusId, decimal TotalQuantity);
public sealed record SalesOrderPage(IReadOnlyList<SalesOrderListRow> Items, int TotalCount, int Page, int PageSize);

/// <summary>Server-side distinct facet request over the allowed (non-deleted) orders table.</summary>
public sealed record SalesOrderFacetRequest(string Field, string? Search = null, int Page = 1, int PageSize = 20)
{
    /// <summary>Active canonical filters; the field's own filter is excluded by the server when computing its facet.</summary>
    public string? Filters { get; init; }
}
public sealed record SalesOrderFacetItem(long Id, string Label, int Count);
public sealed record SalesOrderFacetPage(IReadOnlyList<SalesOrderFacetItem> Items, int Total, int Page, int PageSize);
