namespace Erp.Contracts.Sales;

// Internal application lookup projection, NOT a Rahkaran wire contract.
public sealed record SalesLookup(long Id, string Title, string? Code = null);
// Product lookup enriched with the product's own measurement unit (Rahkaran id + display name).
public sealed record SalesProductLookup(long Id, string Title, string? Code, long UnitId, string UnitName);
public sealed record SalesConfiguration(IReadOnlyList<SalesLookup> SalesTypes, IReadOnlyList<SalesLookup> Units, IReadOnlyList<SalesLookup> Statuses);
public sealed record SalesOrderItemRequest(long ProductId, decimal Quantity, int UnitId, string? Notes, int? ItemId = null,
    DateOnly? SalesRequestedShipByDate = null, bool IsPriority = false);
public sealed record CreateSalesOrderRequest(string OrderNumber, long CustomerId, DateOnly OrderDate, int SalesTypeId, string? Notes, IReadOnlyList<SalesOrderItemRequest> Items, long HeaderProductGroupId = 0);
public sealed record UpdateSalesOrderRequest(long CustomerId, DateOnly OrderDate, int SalesTypeId, string? Notes, IReadOnlyList<SalesOrderItemRequest> Items, long HeaderProductGroupId);
public sealed record SalesOrderItemResponse(int Id, long ProductId, decimal Quantity, int UnitId, string? Notes, string? ItemNumber = null,
    DateOnly? SalesRequestedShipByDate = null, bool IsPriority = false);
public sealed record SalesOrderResponse(int Id, string OrderNumber, long CustomerId, DateOnly OrderDate, int SalesTypeId, int OrderStatusId, long? RahkaranProformaId, string? Notes, IReadOnlyList<SalesOrderItemResponse> Items, long? HeaderProductGroupId = null);
public interface ISalesApi
{
    /// <summary>Low-level transport used by typed methods/tests; UI pages must call typed methods below.</summary>
    Task<T> GetAsync<T>(string path, CancellationToken cancellationToken = default);
    Task<SalesOrderResponse> GetOrderAsync(int id, CancellationToken cancellationToken = default) =>
        GetAsync<SalesOrderResponse>(SalesApiRoutes.Order(id), cancellationToken);
    Task<SalesOrderPage> GetOrdersAsync(SalesOrderListRequest request, CancellationToken cancellationToken = default) =>
        GetAsync<SalesOrderPage>(SalesApiRoutes.Orders(request), cancellationToken);
    Task<SalesOrderFacetPage> GetFacetsAsync(SalesOrderFacetRequest request, CancellationToken cancellationToken = default) =>
        GetAsync<SalesOrderFacetPage>(SalesApiRoutes.Facets(request), cancellationToken);
    Task<IReadOnlyList<SalesLookup>> GetCustomersAsync(CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<SalesLookup>>(SalesApiRoutes.Customers(), cancellationToken);
    Task<IReadOnlyList<SalesLookup>> GetProductGroupsAsync(int groupingId = SalesApiRoutes.DefaultGroupingId, CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<SalesLookup>>(SalesApiRoutes.ProductGroups(groupingId), cancellationToken);
    Task<IReadOnlyList<SalesProductLookup>> GetProductsInGroupAsync(long groupId, int groupingId = SalesApiRoutes.DefaultGroupingId, CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<SalesProductLookup>>(SalesApiRoutes.ProductsInGroup(groupId, groupingId), cancellationToken);
    Task<SalesConfiguration> GetConfigurationAsync(CancellationToken cancellationToken = default) =>
        GetAsync<SalesConfiguration>(SalesApiRoutes.Configuration, cancellationToken);
    Task<SalesOrderResponse> CreateAsync(CreateSalesOrderRequest request, CancellationToken cancellationToken = default);
    Task<SalesOrderResponse> UpdateAsync(int id, UpdateSalesOrderRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
    /// <summary>ERP-074-14: رکوردهای حذف‌شده (DeletedAt) برای سطل زباله.</summary>
    Task<IReadOnlyList<SalesTrashRow>> GetTrashAsync(CancellationToken cancellationToken = default);
    /// <summary>ERP-074-14: بازیابی رکورد حذف‌شده (DeletedAt=NULL).</summary>
    Task RestoreAsync(int id, CancellationToken cancellationToken = default);
    /// <summary>ERP-074-14: تاریخچهٔ audit رکورد (چه کسی/کی ایجاد، اصلاح، حذف).</summary>
    Task<IReadOnlyList<SalesHistoryRow>> GetHistoryAsync(int id, CancellationToken cancellationToken = default);
}
/// <summary>ردیف سطل زبالهٔ سفارش (ERP-074-14).</summary>
public sealed record SalesTrashRow(int Id, string OrderNumber, string CustomerName, DateTimeOffset? DeletedAt);
/// <summary>ردیف تاریخچهٔ audit (ERP-074-14).</summary>
public sealed record SalesHistoryRow(string Action, int? UserId, string? UserName, DateTimeOffset At);
