using Erp.Contracts.Sales;
using Erp.Domain.Sales;

namespace Erp.Application.Sales;

public interface IRahkaranGateway
{
    Task<IReadOnlyList<SalesLookup>> GetCustomersAsync(int state, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SalesLookup>> GetProductGroupsAsync(int groupingId = 576, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SalesLookup>> GetProductsInGroupAsync(long groupId, int groupingId = 576, CancellationToken cancellationToken = default);
}

public sealed class SalesValidationException(string message) : Exception(message);
public sealed class SalesUnavailableException(string message) : Exception(message);
public sealed class SalesConflictException(string message) : Exception(message);

public interface ISalesOrderStore
{
    Task<SalesConfiguration> GetConfigurationAsync(CancellationToken cancellationToken);
    Task<bool> OrderNumberExistsAsync(string number, CancellationToken cancellationToken);
    Task AddAsync(SalesOrder order, CancellationToken cancellationToken);
    Task<SalesOrder?> GetAsync(int id, CancellationToken cancellationToken);
}

public sealed class SalesOrderService(ISalesOrderStore store, IRahkaranGateway gateway)
{
    public async Task<SalesOrderResponse> CreateAsync(CreateSalesOrderRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.OrderNumber) || request.OrderNumber.Length > 50 || request.CustomerId <= 0 || request.OrderDate == default || request.SalesTypeId <= 0
            || request.Notes?.Length > 2000 || request.Items is null || request.Items.Count is < 1 or > 200
            || request.Items.Any(x => x.ProductId <= 0 || x.Quantity <= 0 || x.Quantity > 99999999999999.9999m || decimal.Round(x.Quantity, 4) != x.Quantity || x.UnitId <= 0 || x.Notes?.Length > 1000))
            throw new SalesValidationException("اطلاعات سفارش یا اقلام معتبر نیست.");
        var configuration = await store.GetConfigurationAsync(cancellationToken);
        if (!configuration.SalesTypes.Any(x => x.Id == request.SalesTypeId) || request.Items.Any(i => !configuration.Units.Any(u => u.Id == i.UnitId)))
            throw new SalesValidationException("نوع فروش یا واحد معتبر نیست.");
        var initialStatus = configuration.Statuses.SingleOrDefault(x => x.Id == 1)
            ?? throw new SalesUnavailableException("Initial order status is missing.");
        if (await store.OrderNumberExistsAsync(request.OrderNumber.Trim(), cancellationToken))
            throw new SalesConflictException("شماره سفارش تکراری است.");
        var customer = (await gateway.GetCustomersAsync(2, cancellationToken)).SingleOrDefault(x => x.Id == request.CustomerId);
        if (customer is null) throw new SalesValidationException("مشتری معتبر نیست.");
        var products = new Dictionary<long, SalesLookup>();
        foreach (var group in await gateway.GetProductGroupsAsync(cancellationToken: cancellationToken))
            foreach (var product in await gateway.GetProductsInGroupAsync(group.Id, cancellationToken: cancellationToken)) products.TryAdd(product.Id, product);
        if (request.Items.Any(x => !products.ContainsKey(x.ProductId))) throw new SalesValidationException("کالا معتبر نیست.");
        var order = new SalesOrder
        {
            OrderNumber = request.OrderNumber.Trim(), CustomerId = request.CustomerId, CustomerNumber = customer.Code ?? "", CustomerName = customer.Title,
            OrderDate = request.OrderDate, SalesTypeId = request.SalesTypeId, OrderStatusId = (int)initialStatus.Id,
            Notes = request.Notes, Items = request.Items.Select(x => SalesOrderItem.Create(x.ProductId, x.Quantity, x.UnitId, x.Notes)).ToList()
        };
        foreach (var item in order.Items) { item.ProductNumber = products[item.ProductId].Code ?? ""; item.ProductName = products[item.ProductId].Title; }
        await store.AddAsync(order, cancellationToken);
        return Map(order);
    }

    public async Task<SalesOrderResponse?> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var order = await store.GetAsync(id, cancellationToken);
        return order is null ? null : Map(order);
    }

    private static SalesOrderResponse Map(SalesOrder order) => new(order.Id, order.OrderNumber, order.CustomerId, order.OrderDate,
        order.SalesTypeId, order.OrderStatusId, order.RahkaranProformaId, order.Notes,
        order.Items.Select(x => new SalesOrderItemResponse(x.Id, x.ProductId, x.Quantity, x.UnitId, x.Notes)).ToList());
}
