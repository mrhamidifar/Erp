using Erp.Application.Sales;
using Erp.Contracts.Sales;

namespace Erp.Application.Tests;

public sealed class SalesOrderServiceTests
{
    [Fact]
    public async Task Valid_order_is_written_and_read_by_service()
    {
        var store = new Store();
        var service = new SalesOrderService(store, new Gateway());
        var created = await service.CreateAsync(new("SO-1", 12, new DateOnly(2026, 12, 13), 1, "header", [new(41, 2, 1, "line")]));
        Assert.Equal(1, created.Id);
        var read = await service.GetAsync(created.Id);
        Assert.Equal("SO-1", read!.OrderNumber);
        Assert.Equal(2, Assert.Single(read.Items).Quantity);
    }
    private sealed class Store : ISalesOrderStore
    {
        private Erp.Domain.Sales.SalesOrder? order;
        public Task<SalesConfiguration> GetConfigurationAsync(CancellationToken ct) => Task.FromResult(new SalesConfiguration([new(1,"Normal")], [new(1,"Piece")], [new(1,"Registered")]));
        public Task<bool> OrderNumberExistsAsync(string number, CancellationToken ct) => Task.FromResult(false);
        public Task AddAsync(Erp.Domain.Sales.SalesOrder value, CancellationToken ct) { value.Id = 1; order = value; return Task.CompletedTask; }
        public Task<Erp.Domain.Sales.SalesOrder?> GetAsync(int id, CancellationToken ct) => Task.FromResult(order);
    }
    private sealed class Gateway : IRahkaranGateway
    {
        public Task<IReadOnlyList<SalesLookup>> GetCustomersAsync(int state, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<SalesLookup>>([new(12,"Customer","C12")]);
        public Task<IReadOnlyList<SalesLookup>> GetProductGroupsAsync(int groupingId = 576, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<SalesLookup>>([new(8,"Group")]);
        public Task<IReadOnlyList<SalesLookup>> GetProductsInGroupAsync(long groupId, int groupingId = 576, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<SalesLookup>>([new(41,"Product","P41")]);
    }

    [Fact]
    public async Task Invalid_order_is_rejected_before_store_access()
    {
        var service = new SalesOrderService(null!, null!);
        await Assert.ThrowsAsync<SalesValidationException>(() => service.CreateAsync(
            new CreateSalesOrderRequest("", 0, default, 0, null, [])));
    }
}
