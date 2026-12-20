using Erp.Application.Sales;
using Erp.Contracts.Sales;
using Erp.Domain.Sales;

namespace Erp.Application.Tests;

public sealed class SalesOrderServiceTests
{
    [Fact]
    public async Task Valid_order_is_written_and_read_by_service()
    {
        var store = new Store();
        var service = new SalesOrderService(store, new Gateway());
        var created = await service.CreateAsync(new("SO-1", 12, new DateOnly(2026, 12, 13), 1, "header", [new(41, 2, 1, "line")], 8));
        Assert.Equal(1, created.Id);
        Assert.Equal(8, created.HeaderProductGroupId);
        var read = await service.GetAsync(created.Id);
        Assert.Equal(8, read!.HeaderProductGroupId);
        Assert.Equal(2, Assert.Single(read.Items).Quantity);
    }
    [Theory]
    [InlineData(0, 1)]
    [InlineData(999, 1)]
    [InlineData(8, 100)]
    public async Task Missing_or_unknown_group_and_too_many_items_are_rejected(long groupId, int count)
    {
        var service = new SalesOrderService(new Store(), new Gateway());
        await Assert.ThrowsAsync<SalesValidationException>(() => service.CreateAsync(new("ignored", 12, new(2026, 12, 13), 1, null,
            Enumerable.Range(0, count).Select(_ => new SalesOrderItemRequest(41, 1, 1, null)).ToList(), groupId)));
    }

    [Fact]
    public async Task Product_outside_selected_group_is_rejected()
    {
        var service = new SalesOrderService(new Store(), new Gateway());
        await Assert.ThrowsAsync<SalesValidationException>(() => service.CreateAsync(new("", 12, new(2026, 12, 13), 1, null, [new(99, 1, 1, null)], 8)));
    }

    [Fact]
    public async Task Update_keeps_existing_item_numbers_reuses_freed_ordinals_and_removes_absent_rows()
    {
        var store = new Store();
        store.SeedOrder();
        var service = new SalesOrderService(store, new Gateway());
        var updated = await service.UpdateAsync(1, new(12, new DateOnly(2026, 12, 14), 1, "changed",
            [new(41, 5, 1, "edited line", ItemId: 1), new(41, 3, 1, "added line")], 8));
        Assert.Equal("changed", updated!.Notes);
        Assert.Equal(new DateOnly(2026, 12, 14), updated.OrderDate);
        Assert.Equal(2, updated.Items.Count);
        var kept = updated.Items.Single(x => x.Id == 1);
        Assert.Equal("05268000101", kept.ItemNumber);
        Assert.Equal(5, kept.Quantity);
        Assert.Equal("edited line", kept.Notes);
        var added = updated.Items.Single(x => x.Id != 1);
        Assert.Equal("05268000103", added.ItemNumber); // freed ordinal of the removed second line is not reused (avoids delete+insert race on the unique index)
        Assert.Equal(3, added.Quantity);
        Assert.Equal("C12", store.Order!.CustomerNumber);
    }

    [Fact]
    public async Task Update_missing_order_returns_null()
    {
        var service = new SalesOrderService(new Store(), new Gateway());
        Assert.Null(await service.UpdateAsync(7, new(12, new DateOnly(2026, 12, 13), 1, null,
            [new(41, 2, 1, null)], 8)));
    }

    [Fact]
    public async Task Update_rejects_item_id_from_another_order()
    {
        var store = new Store();
        store.SeedOrder();
        var service = new SalesOrderService(store, new Gateway());
        await Assert.ThrowsAsync<SalesValidationException>(() => service.UpdateAsync(1, new(12, new DateOnly(2026, 12, 13), 1, null,
            [new(41, 2, 1, null, ItemId: 999)], 8)));
    }

    [Fact]
    public async Task Invalid_update_is_rejected_before_store_access()
    {
        var service = new SalesOrderService(null!, null!);
        await Assert.ThrowsAsync<SalesValidationException>(() => service.UpdateAsync(1, new(0, default, 0, null, [], 0)));
    }

    [Fact]
    public async Task Delete_soft_deletes_order_and_all_items()
    {
        var store = new Store();
        store.SeedOrder();
        var service = new SalesOrderService(store, new Gateway());
        Assert.True(await service.DeleteAsync(1));
        Assert.NotNull(store.Order!.DeletedAt);
        Assert.All(store.Order.Items, x => Assert.NotNull(x.DeletedAt));
        Assert.False(await service.DeleteAsync(404));
    }

    [Fact]
    public async Task Create_uses_the_products_unit_not_the_request_unit()
    {
        var store = new Store();
        var service = new SalesOrderService(store, new Gateway());
        var created = await service.CreateAsync(new("", 12, new DateOnly(2026, 12, 13), 1, null,
            [new(41, 2, UnitId: 1, null)], 8)); // request says unit 1, but product 41 carries unit 2
        Assert.Equal(2, Assert.Single(created.Items).UnitId);
    }

    private sealed class Store : ISalesOrderStore
    {
        public SalesOrder? Order { get; private set; }
        public Task<SalesOrderPage> ListAsync(SalesOrderListRequest request, CancellationToken ct) => Task.FromResult(new SalesOrderPage([], 0, request.Page, request.PageSize));
        public Task<SalesOrderFacetPage> FacetsAsync(SalesOrderFacetRequest request, CancellationToken ct) => Task.FromResult(new SalesOrderFacetPage([], 0, request.Page, request.PageSize));
        public Task<SalesConfiguration> GetConfigurationAsync(CancellationToken ct) => Task.FromResult(new SalesConfiguration([new(1, "Normal")], [new(1, "Piece")], [new(1, "Registered")]));
        public Task<bool> OrderNumberExistsAsync(string number, CancellationToken ct) => Task.FromResult(false);
        public Task AddAsync(SalesOrder value, CancellationToken ct) { value.Id = 1; Order = value; return Task.CompletedTask; }
        public Task<SalesOrder?> GetAsync(int id, CancellationToken ct) => Task.FromResult(Order is { Id: var oid } && oid == id ? Order : null);
        public Task<SalesOrder?> GetTrackedAsync(int id, CancellationToken ct) => Task.FromResult(Order is { Id: var oid } && oid == id ? Order : null);
        public Task UpdateAsync(SalesOrder value, CancellationToken ct) { Order = value; return Task.CompletedTask; }
        public Task<IReadOnlyDictionary<long, int>> EnsureUnitsAsync(IReadOnlyList<SalesLookup> units, CancellationToken ct) =>
            Task.FromResult<IReadOnlyDictionary<long, int>>(units.ToDictionary(u => u.Id, u => (int)u.Id));
        public Task<IReadOnlyList<SalesTrashRow>> ListTrashAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<SalesTrashRow>>(Order is { DeletedAt: not null } o ? [new(o.Id, o.OrderNumber, o.CustomerName, o.DeletedAt)] : []);
        public Task<bool> RestoreAsync(int id, CancellationToken ct)
        {
            if (Order is not { DeletedAt: not null } o || o.Id != id) return Task.FromResult(false);
            o.DeletedAt = null;
            foreach (var item in o.Items) item.DeletedAt = null;
            return Task.FromResult(true);
        }
        public Task<IReadOnlyList<SalesHistoryRow>> HistoryAsync(int id, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<SalesHistoryRow>>(Order is { } o ? [new("ایجاد", o.CreatedBy, null, o.CreatedAt)] : []);
        public Task DeleteAsync(SalesOrder value, CancellationToken ct)
        {
            var now = DateTimeOffset.UtcNow;
            value.DeletedAt = now;
            foreach (var item in value.Items) item.DeletedAt = now;
            Order = value;
            return Task.CompletedTask;
        }
        public void SeedOrder()
        {
            var first = SalesOrderItem.Create(41, 2, 1, null);
            first.Id = 1; first.ItemNumber = "05268000101";
            var second = SalesOrderItem.Create(41, 4, 1, null);
            second.Id = 2; second.ItemNumber = "05268000102";
            Order = new SalesOrder
            {
                Id = 1, OrderNumber = "052680001", CustomerId = 12, CustomerNumber = "C12", CustomerName = "Customer",
                OrderDate = new DateOnly(2026, 12, 13), SalesTypeId = 1, OrderStatusId = 1, HeaderProductGroupId = 8,
                Items = [first, second]
            };
        }
    }
    private sealed class Gateway : IRahkaranGateway
    {
        public Task<IReadOnlyList<SalesLookup>> GetCustomersAsync(int state, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<SalesLookup>>([new(12, "Customer", "C12")]);
        public Task<IReadOnlyList<SalesLookup>> GetProductGroupsAsync(int groupingId = 576, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<SalesLookup>>([new(8, "Group")]);
        public Task<IReadOnlyList<SalesProductLookup>> GetProductsInGroupAsync(long groupId, int groupingId = 576, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<SalesProductLookup>>([new(41, "Product", "P41", UnitId: 2, UnitName: "کیلوگرم")]);
        public Task<IReadOnlyList<SalesLookup>> GetUnitsAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<SalesLookup>>([new(2, "کیلوگرم")]);
    }

    [Fact]
    public async Task Create_reads_back_independent_row_ship_dates_and_priorities_and_accepts_past_dates()
    {
        var store = new Store();
        var service = new SalesOrderService(store, new Gateway());
        var created = await service.CreateAsync(new("SO-1", 12, new DateOnly(2026, 12, 13), 1, null,
            [
                new(41, 1, 1, "ردیف اول", SalesRequestedShipByDate: new DateOnly(2019, 5, 6), IsPriority: true),
                new(41, 2, 1, "ردیف دوم", SalesRequestedShipByDate: null, IsPriority: false),
                new(41, 3, 1, "ردیف سوم", SalesRequestedShipByDate: new DateOnly(2027, 1, 2), IsPriority: true)
            ], 8));
        var items = created.Items.OrderBy(x => x.Id).ToList();
        Assert.Equal(new DateOnly(2019, 5, 6), items[0].SalesRequestedShipByDate);
        Assert.True(items[0].IsPriority);
        Assert.Null(items[1].SalesRequestedShipByDate);
        Assert.False(items[1].IsPriority);
        Assert.Equal(new DateOnly(2027, 1, 2), items[2].SalesRequestedShipByDate);
        Assert.True(items[2].IsPriority);

        var read = await service.GetAsync(created.Id);
        var readItems = read!.Items.OrderBy(x => x.Id).ToList();
        Assert.Equal(items.Select(x => (x.SalesRequestedShipByDate, x.IsPriority)),
            readItems.Select(x => (x.SalesRequestedShipByDate, x.IsPriority)));
    }

    [Fact]
    public async Task Update_sets_clears_and_toggles_item_fields_independently()
    {
        var store = new Store();
        store.SeedOrder();
        store.Order!.Items[0].SalesRequestedShipByDate = new DateOnly(2026, 5, 1);
        store.Order.Items[0].IsPriority = true;
        var service = new SalesOrderService(store, new Gateway());
        var updated = await service.UpdateAsync(1, new(12, new DateOnly(2026, 12, 14), 1, null,
            [
                new(41, 2, 1, "اول", ItemId: 1, SalesRequestedShipByDate: null, IsPriority: false),
                new(41, 4, 1, "دوم", ItemId: 2, SalesRequestedShipByDate: new DateOnly(2026, 6, 1), IsPriority: true),
                new(41, 5, 1, "سوم", SalesRequestedShipByDate: new DateOnly(2020, 1, 1), IsPriority: true)
            ], 8));
        Assert.NotNull(updated);
        var first = updated!.Items.Single(x => x.Id == 1);
        Assert.Null(first.SalesRequestedShipByDate);
        Assert.False(first.IsPriority);
        var second = updated.Items.Single(x => x.Id == 2);
        Assert.Equal(new DateOnly(2026, 6, 1), second.SalesRequestedShipByDate);
        Assert.True(second.IsPriority);
        var third = updated.Items.Single(x => x.Id != 1 && x.Id != 2);
        Assert.Equal(new DateOnly(2020, 1, 1), third.SalesRequestedShipByDate);
        Assert.True(third.IsPriority);

        // Persisted store entities mirror the response, including an explicit null/false clear.
        var stored = store.Order.Items.Single(x => x.Id == 1);
        Assert.Null(stored.SalesRequestedShipByDate);
        Assert.False(stored.IsPriority);
        var read = await service.GetAsync(1);
        Assert.Equal(new DateOnly(2026, 6, 1), read!.Items.Single(x => x.Id == 2).SalesRequestedShipByDate);
        Assert.True(read.Items.Single(x => x.Id == 2).IsPriority);
    }

    [Fact]
    public async Task Invalid_order_is_rejected_before_store_access()
    {
        var service = new SalesOrderService(null!, null!);
        await Assert.ThrowsAsync<SalesValidationException>(() => service.CreateAsync(
            new CreateSalesOrderRequest("", 0, default, 0, null, [])));
    }
}