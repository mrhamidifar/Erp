using Bunit;
using Erp.Contracts.Ui;
using Erp.UI.Shared.Desktop;
using Erp.UI.Shared.Desktop.State;
using Erp.UI.Shared.Registry;
using Erp.UI.Shared.Sales;
using Erp.Contracts.Sales;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;

namespace Erp.UI.Shared.Tests;

public sealed class UiPreferencesClientTests
{
    internal sealed class FakeUiPreferencesApi : IUiPreferencesApi
    {
        public List<UiGridViewDto> Views { get; } = [];
        public List<UiPinnedRecordDto> Pins { get; } = [];
        public List<int> DeletedViewIds { get; } = [];
        public List<int> UnpinnedIds { get; } = [];
        public Exception? Error { get; set; }
        public Exception? PinError { get; set; }
        private int nextViewId = 1, nextPinId = 1;

        public Task<IReadOnlyList<UiGridViewDto>> GetGridViewsAsync(string? gridKey = null, CancellationToken cancellationToken = default)
        {
            if (Error is not null) return Task.FromException<IReadOnlyList<UiGridViewDto>>(Error);
            IReadOnlyList<UiGridViewDto> result = string.IsNullOrWhiteSpace(gridKey)
                ? Views.ToList()
                : Views.Where(v => v.GridKey == gridKey).ToList();
            return Task.FromResult(result);
        }

        public Task<UiGridViewDto> SaveGridViewAsync(SaveUiGridViewRequest request, CancellationToken cancellationToken = default)
        {
            if (Error is not null) return Task.FromException<UiGridViewDto>(Error);
            var hidden = request.HiddenColumns?.ToList() ?? [];
            var order = request.ColumnOrder?.ToList() ?? [];
            var filters = request.Filters is null ? null : new Dictionary<string, string>(request.Filters);
            var existing = Views.FindIndex(v => v.GridKey == request.GridKey && v.Name == request.Name);
            var dto = new UiGridViewDto(existing >= 0 ? Views[existing].Id : nextViewId++, request.GridKey, request.Name, hidden, order, request.SortProperty, request.SortDescending, filters);
            if (existing >= 0) Views[existing] = dto; else Views.Add(dto);
            return Task.FromResult(dto);
        }

        public Task DeleteGridViewAsync(int id, CancellationToken cancellationToken = default)
        {
            DeletedViewIds.Add(id);
            Views.RemoveAll(v => v.Id == id);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<UiPinnedRecordDto>> GetPinnedAsync(CancellationToken cancellationToken = default)
        {
            if (Error is not null) return Task.FromException<IReadOnlyList<UiPinnedRecordDto>>(Error);
            return Task.FromResult<IReadOnlyList<UiPinnedRecordDto>>(Pins.ToList());
        }

        public Task<UiPinnedRecordDto> PinAsync(PinUiRecordRequest request, CancellationToken cancellationToken = default)
        {
            if ((PinError ?? Error) is { } pinError) return Task.FromException<UiPinnedRecordDto>(pinError);
            var existing = Pins.FindIndex(p => p.RecordType == request.RecordType && p.RecordId == request.RecordId);
            var dto = new UiPinnedRecordDto(existing >= 0 ? Pins[existing].Id : nextPinId++, request.RecordType, request.RecordId, request.Title, request.Subtitle);
            if (existing >= 0) Pins[existing] = dto; else Pins.Add(dto);
            return Task.FromResult(dto);
        }

        public Task UnpinAsync(int id, CancellationToken cancellationToken = default)
        {
            UnpinnedIds.Add(id);
            Pins.RemoveAll(p => p.Id == id);
            return Task.CompletedTask;
        }
    }

    private static BunitContext Context(IUiPreferencesApi? prefs = null, ISalesApi? sales = null)
    {
        var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddMudServices();
        if (prefs is not null) ctx.Services.AddSingleton(prefs);
        if (sales is not null) ctx.Services.AddSingleton(sales);
        ctx.Services.AddSingleton<DesktopState>(new DesktopState());
        ctx.Services.AddSingleton<IWindowRegistry>(new InMemoryWindowRegistry());
        return ctx;
    }

    [Fact]
    public async Task Remote_grid_view_store_roundtrips_hidden_order_sort_filter_and_delete()
    {
        var api = new FakeUiPreferencesApi();
        var store = new Components.RemoteGridViewStore(api);
        var saved = await store.SaveAsync("orders", new Components.ErpGridView("نمای من", ["Name"], "OrderNumber", true, new Dictionary<string, string> { ["customerId"] = "7" }, 0, null, ["OrderNumber", "Name"]));
        Assert.True(saved.Id > 0);
        var loaded = Assert.Single(await store.GetAsync("orders"));
        Assert.Equal("نمای من", loaded.Name);
        Assert.Equal(["Name"], loaded.HiddenColumns);
        Assert.Equal(["OrderNumber", "Name"], loaded.ColumnOrder);
        Assert.Equal("OrderNumber", loaded.SortProperty);
        Assert.True(loaded.SortDescending);
        Assert.Equal("7", loaded.Filters!["customerId"]);
        await store.DeleteAsync(saved.Id);
        Assert.Empty(await store.GetAsync("orders"));
        Assert.Equal([saved.Id], api.DeletedViewIds);
    }

    [Fact]
    public async Task Sales_list_applying_saved_view_shows_filter_value_in_input()
    {
        var prefs = new FakeUiPreferencesApi();
        prefs.Views.Add(new UiGridViewDto(1, "sales-order-list", "نمای فیلتر", [], [], null, false,
            new Dictionary<string, string> { ["orderNumber"] = "052680001" }));
        var api = new SalesOrderInteractionTests.FakeSalesApi();
        await using var ctx = Context(prefs, api);
        ctx.Services.AddSingleton<Components.IErpGridViewStore, Components.RemoteGridViewStore>();
        var cut = ctx.Render<SalesOrderListWindow>();
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("tbody tr")));
        cut.Find("[data-grid-save-view]").Click();
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("[data-grid-view='نمای فیلتر']")));
        await cut.InvokeAsync(() => cut.Find("[data-grid-view='نمای فیلتر']").Click());
        cut.WaitForAssertion(() => Assert.Contains(api.Paths, p => p.Contains("orderNumber=052680001")));
        cut.WaitForAssertion(() => Assert.Equal("true", cut.Find("[data-col-filter='orderNumber']").GetAttribute("data-filter-active")));
        Assert.Contains(api.Paths, p => Uri.UnescapeDataString(p).Contains("filters=orderNumber:contains:052680001", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Sales_list_pins_and_unpins_record_through_persistent_preferences()
    {
        var api = new SalesOrderInteractionTests.FakeSalesApi();
        var prefs = new FakeUiPreferencesApi();
        await using var ctx = Context(prefs, api);
        var cut = ctx.Render<SalesOrderListWindow>();
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("[data-pin]")));
        Assert.Contains("پین", cut.Find("[data-pin]").TextContent);
        await cut.InvokeAsync(() => cut.Find("[data-pin]").Click());
        cut.WaitForAssertion(() => Assert.Single(prefs.Pins));
        Assert.Equal(67891, prefs.Pins[0].RecordId);
        Assert.Equal("sales-order", prefs.Pins[0].RecordType);
        cut.WaitForAssertion(() => Assert.Contains("حذف پین", cut.Find("[data-pin]").TextContent));
        await cut.InvokeAsync(() => cut.Find("[data-pin]").Click());
        cut.WaitForAssertion(() => Assert.Empty(prefs.Pins));
        Assert.Single(prefs.UnpinnedIds);
        cut.WaitForAssertion(() => Assert.Contains("پین", cut.Find("[data-pin]").TextContent));
    }

    [Fact]
    public async Task Palette_lists_persistent_pinned_records_and_opens_them()
    {
        var prefs = new FakeUiPreferencesApi();
        prefs.Pins.Add(new UiPinnedRecordDto(5, "sales-order", 67891, "سفارش 052680001", "مشتری آزمایشی"));
        var api = new SalesOrderInteractionTests.FakeSalesApi();
        await using var ctx = Context(prefs, api);
        var cut = ctx.Render<ErpCommandPalette>(p => p.Add(x => x.Visible, true));
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("[data-pinned-record='5']")));
        Assert.Contains("۰۵۲۶۸۰۰۰۱", cut.Find("[data-pinned-record='5']").TextContent);
        await cut.InvokeAsync(() => cut.Find("[data-pinned-record='5']").Click());
        cut.WaitForAssertion(() => Assert.Contains(prefs.Pins, p => p.RecordId == 67891));
        var state = ctx.Services.GetRequiredService<DesktopState>();
        cut.WaitForAssertion(() => Assert.Contains(state.Windows, w => w.Descriptor.Code == "sales-order"));
    }
}
