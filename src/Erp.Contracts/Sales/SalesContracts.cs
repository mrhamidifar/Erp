namespace Erp.Contracts.Sales;

// Internal application lookup projection, NOT a Rahkaran wire contract.
public sealed record SalesLookup(long Id, string Title, string? Code = null);
// Product lookup enriched with the product's own measurement unit (Rahkaran id + display name).
public sealed record SalesProductLookup(long Id, string Title, string? Code, long UnitId, string UnitName);
public sealed record SalesConfiguration(IReadOnlyList<SalesLookup> SalesTypes, IReadOnlyList<SalesLookup> Units, IReadOnlyList<SalesLookup> Statuses);
public sealed record SalesOrderItemRequest(long ProductId, decimal Quantity, int UnitId, string? Notes, int? ItemId = null);
public sealed record CreateSalesOrderRequest(string OrderNumber, long CustomerId, DateOnly OrderDate, int SalesTypeId, string? Notes, IReadOnlyList<SalesOrderItemRequest> Items, long HeaderProductGroupId = 0);
public sealed record UpdateSalesOrderRequest(long CustomerId, DateOnly OrderDate, int SalesTypeId, string? Notes, IReadOnlyList<SalesOrderItemRequest> Items, long HeaderProductGroupId);
public sealed record SalesOrderItemResponse(int Id, long ProductId, decimal Quantity, int UnitId, string? Notes, string? ItemNumber = null);
public sealed record SalesOrderResponse(int Id, string OrderNumber, long CustomerId, DateOnly OrderDate, int SalesTypeId, int OrderStatusId, long? RahkaranProformaId, string? Notes, IReadOnlyList<SalesOrderItemResponse> Items, long? HeaderProductGroupId = null);
public interface ISalesApi
{
    Task<T> GetAsync<T>(string path, CancellationToken cancellationToken = default);
    Task<SalesOrderResponse> CreateAsync(CreateSalesOrderRequest request, CancellationToken cancellationToken = default);
    Task<SalesOrderResponse> UpdateAsync(int id, UpdateSalesOrderRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
