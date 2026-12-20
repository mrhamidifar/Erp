using Erp.Contracts.Sales;
using Erp.Domain.Sales;

namespace Erp.Application.Sales;

public interface IRahkaranGateway
{
    Task<IReadOnlyList<SalesLookup>> GetCustomersAsync(int state, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SalesLookup>> GetProductGroupsAsync(int groupingId = 576, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SalesProductLookup>> GetProductsInGroupAsync(long groupId, int groupingId = 576, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SalesLookup>> GetUnitsAsync(CancellationToken cancellationToken = default);
}

public sealed class SalesValidationException(string message) : Exception(message);
public sealed class SalesUnavailableException(string message) : Exception(message);
public sealed class SalesConflictException(string message) : Exception(message);

public interface ISalesOrderStore
{
    Task<SalesOrderPage> ListAsync(SalesOrderListRequest request, CancellationToken cancellationToken);
    /// <summary>ERP-074: سرورساید facet مقادیر متمایز ستون از سفارش‌های مجاز (بدون حذف‌شده‌ها)، با اعمال سایر فیلترهای فعال.</summary>
    Task<SalesOrderFacetPage> FacetsAsync(SalesOrderFacetRequest request, CancellationToken cancellationToken);
    Task<SalesConfiguration> GetConfigurationAsync(CancellationToken cancellationToken);
    Task<bool> OrderNumberExistsAsync(string number, CancellationToken cancellationToken);
    Task AddAsync(SalesOrder order, CancellationToken cancellationToken);
    Task<SalesOrder?> GetAsync(int id, CancellationToken cancellationToken);
    Task<SalesOrder?> GetTrackedAsync(int id, CancellationToken cancellationToken);
    Task UpdateAsync(SalesOrder order, CancellationToken cancellationToken);
    Task DeleteAsync(SalesOrder order, CancellationToken cancellationToken);
    Task<IReadOnlyDictionary<long, int>> EnsureUnitsAsync(IReadOnlyList<SalesLookup> units, CancellationToken cancellationToken);
    /// <summary>ERP-074-14: سفارش‌های حذف‌شده (DeletedAt) — سطل زباله.</summary>
    Task<IReadOnlyList<SalesTrashRow>> ListTrashAsync(CancellationToken cancellationToken);
    /// <summary>ERP-074-14: بازیابی سفارش حذف‌شده (DeletedAt=NULL روی هدر و اقلام).</summary>
    Task<bool> RestoreAsync(int id, CancellationToken cancellationToken);
    /// <summary>ERP-074-14: تاریخچهٔ audit سفارش.</summary>
    Task<IReadOnlyList<SalesHistoryRow>> HistoryAsync(int id, CancellationToken cancellationToken);
}

public sealed class SalesOrderService(ISalesOrderStore store, IRahkaranGateway gateway)
{
    public async Task<SalesOrderResponse> CreateAsync(CreateSalesOrderRequest request, CancellationToken cancellationToken = default)
    {
        ValidateRequest(request.CustomerId, request.OrderDate, request.SalesTypeId, request.Notes, request.Items, request.HeaderProductGroupId);
        var configuration = await store.GetConfigurationAsync(cancellationToken);
        var (customer, products) = await ResolveCustomerGroupProductsAsync(
            request.CustomerId, request.HeaderProductGroupId, request.SalesTypeId, request.Items, configuration, cancellationToken);
        var unitMap = await store.EnsureUnitsAsync(ItemUnits(request.Items, products), cancellationToken);
        var initialStatus = configuration.Statuses.SingleOrDefault(x => x.Id == 1)
            ?? throw new SalesUnavailableException("Initial order status is missing.");
        var order = new SalesOrder
        {
            HeaderProductGroupId = request.HeaderProductGroupId, CustomerId = request.CustomerId, CustomerNumber = customer.Code ?? "", CustomerName = customer.Title,
            OrderDate = request.OrderDate, SalesTypeId = request.SalesTypeId, OrderStatusId = (int)initialStatus.Id,
            Notes = request.Notes, Items = request.Items.Select(x => SalesOrderItem.Create(x.ProductId, x.Quantity, unitMap[products[x.ProductId].UnitId], x.Notes, x.SalesRequestedShipByDate, x.IsPriority)).ToList()
        };
        ApplyProductSnapshots(order.Items, products);
        await store.AddAsync(order, cancellationToken);
        return Map(order);
    }

    public async Task<SalesOrderResponse?> UpdateAsync(int id, UpdateSalesOrderRequest request, CancellationToken cancellationToken = default)
    {
        ValidateRequest(request.CustomerId, request.OrderDate, request.SalesTypeId, request.Notes, request.Items, request.HeaderProductGroupId);
        var configuration = await store.GetConfigurationAsync(cancellationToken);
        var (customer, products) = await ResolveCustomerGroupProductsAsync(
            request.CustomerId, request.HeaderProductGroupId, request.SalesTypeId, request.Items, configuration, cancellationToken);
        var unitMap = await store.EnsureUnitsAsync(ItemUnits(request.Items, products), cancellationToken);
        var order = await store.GetTrackedAsync(id, cancellationToken);
        if (order is null) return null;

        order.CustomerId = request.CustomerId; order.CustomerNumber = customer.Code ?? ""; order.CustomerName = customer.Title;
        order.HeaderProductGroupId = request.HeaderProductGroupId;
        order.OrderDate = request.OrderDate; order.SalesTypeId = request.SalesTypeId; order.Notes = request.Notes;

        // Reconcile items: existing rows (matched by ItemId) keep their Id and ItemNumber; removed
        // rows are deleted; new rows receive the smallest free item ordinals for this header.
        // Freed ordinals of removed rows are deliberately NOT reused: the removed row still occupies
        // the unique index when the insert is issued, so reusing it would race into a 409.
        var used = new HashSet<int>(order.Items
            .Where(x => x.ItemNumber is { Length: 11 } && int.TryParse(x.ItemNumber[^2..], out _))
            .Select(x => int.Parse(x.ItemNumber![^2..])));
        var existing = order.Items.ToDictionary(x => x.Id);
        foreach (var requested in request.Items)
        {
            if (requested.ItemId is not { } requestedId) continue;
            if (!existing.Remove(requestedId, out var item))
                throw new SalesValidationException("شناسه قلم سفارش معتبر نیست.");
            item.ProductId = requested.ProductId; item.Quantity = requested.Quantity;
            item.UnitId = unitMap[products[requested.ProductId].UnitId]; item.Notes = requested.Notes;
            item.SalesRequestedShipByDate = requested.SalesRequestedShipByDate; item.IsPriority = requested.IsPriority;
        }
        foreach (var removed in existing.Values) order.Items.Remove(removed);

        foreach (var requested in request.Items.Where(x => x.ItemId is null))
        {
            var ordinal = Enumerable.Range(1, 99).FirstOrDefault(o => used.Add(o));
            if (ordinal == 0) throw new SalesValidationException("شماره قلم جدید در دسترس نیست.");
            var added = SalesOrderItem.Create(requested.ProductId, requested.Quantity, unitMap[products[requested.ProductId].UnitId], requested.Notes, requested.SalesRequestedShipByDate, requested.IsPriority);
            added.ItemNumber = SalesOrderNumber.Item(order.OrderNumber, ordinal);
            order.Items.Add(added);
        }
        ApplyProductSnapshots(order.Items, products);
        await store.UpdateAsync(order, cancellationToken);
        return Map(order);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var order = await store.GetTrackedAsync(id, cancellationToken);
        if (order is null) return false;
        await store.DeleteAsync(order, cancellationToken);
        return true;
    }

    public async Task<SalesOrderResponse?> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var order = await store.GetAsync(id, cancellationToken);
        return order is null ? null : Map(order);
    }

    public Task<IReadOnlyList<SalesTrashRow>> GetTrashAsync(CancellationToken cancellationToken = default) => store.ListTrashAsync(cancellationToken);

    public Task<bool> RestoreAsync(int id, CancellationToken cancellationToken = default) => store.RestoreAsync(id, cancellationToken);

    public Task<IReadOnlyList<SalesHistoryRow>> GetHistoryAsync(int id, CancellationToken cancellationToken = default) => store.HistoryAsync(id, cancellationToken);

    private static void ValidateRequest(long customerId, DateOnly orderDate, int salesTypeId, string? notes,
        IReadOnlyList<SalesOrderItemRequest> items, long headerProductGroupId)
    {
        if (headerProductGroupId <= 0 || customerId <= 0 || orderDate == default || salesTypeId <= 0
            || notes?.Length > 2000 || items is null || items.Count is < 1 or > 99
            || items.Any(x => x.ProductId <= 0 || x.Quantity <= 0 || x.Quantity > 99999999999999.9999m || decimal.Round(x.Quantity, 4) != x.Quantity || x.Notes?.Length > 1000))
            throw new SalesValidationException("اطلاعات سفارش یا اقلام معتبر نیست.");
    }

    private async Task<(SalesLookup Customer, IReadOnlyDictionary<long, SalesProductLookup> Products)> ResolveCustomerGroupProductsAsync(
        long customerId, long headerProductGroupId, int salesTypeId, IReadOnlyList<SalesOrderItemRequest> items,
        SalesConfiguration configuration, CancellationToken cancellationToken)
    {
        if (!configuration.SalesTypes.Any(x => x.Id == salesTypeId))
            throw new SalesValidationException("نوع فروش یا واحد معتبر نیست.");
        var customer = (await gateway.GetCustomersAsync(2, cancellationToken)).SingleOrDefault(x => x.Id == customerId);
        if (customer is null) throw new SalesValidationException("مشتری معتبر نیست.");
        if (!(await gateway.GetProductGroupsAsync(cancellationToken: cancellationToken)).Any(x => x.Id == headerProductGroupId))
            throw new SalesValidationException("گروه کالا معتبر نیست.");
        var products = (await gateway.GetProductsInGroupAsync(headerProductGroupId, cancellationToken: cancellationToken)).ToDictionary(x => x.Id);
        if (items.Any(x => !products.ContainsKey(x.ProductId))) throw new SalesValidationException("کالا معتبر نیست.");
        return (customer, products);
    }

    private static IReadOnlyList<SalesLookup> ItemUnits(IReadOnlyList<SalesOrderItemRequest> items, IReadOnlyDictionary<long, SalesProductLookup> products) =>
        items.Select(x => products[x.ProductId]).Where(p => p.UnitId > 0)
            .Select(p => new SalesLookup(p.UnitId, p.UnitName))
            .Distinct().ToList();

    private static void ApplyProductSnapshots(IEnumerable<SalesOrderItem> items, IReadOnlyDictionary<long, SalesProductLookup> products)
    {
        foreach (var item in items)
        {
            item.ProductNumber = products[item.ProductId].Code ?? "";
            item.ProductName = products[item.ProductId].Title;
        }
    }

    private static SalesOrderResponse Map(SalesOrder order) => new(order.Id, order.OrderNumber, order.CustomerId, order.OrderDate,
        order.SalesTypeId, order.OrderStatusId, order.RahkaranProformaId, order.Notes,
        order.Items.Select(x => new SalesOrderItemResponse(x.Id, x.ProductId, x.Quantity, x.UnitId, x.Notes, x.ItemNumber, x.SalesRequestedShipByDate, x.IsPriority)).ToList(), order.HeaderProductGroupId);
}