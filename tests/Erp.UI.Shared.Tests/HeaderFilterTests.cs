using Bunit;
using Erp.Contracts.Sales;
using Erp.UI.Shared.Components;
using Erp.UI.Shared.Sales;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;

namespace Erp.UI.Shared.Tests;

/// <summary>ERP-074: typed per-column header filters in the shared ErpDataGrid on the sales order list.</summary>
public sealed class HeaderFilterTests
{
    private static BunitContext Context(ISalesApi api, IErpGridViewStore? store = null)
    {
        var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddMudServices();
        ctx.Services.AddSingleton(api);
        if (store is not null) ctx.Services.AddSingleton(store);
        return ctx;
    }

    private static async Task<IRenderedComponent<SalesOrderListWindow>> RenderListAsync(BunitContext ctx)
    {
        var cut = ctx.Render<SalesOrderListWindow>();
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("tbody tr")));
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("[data-col-filter]")));
        return cut;
    }

    private static string Decoded(string path) => Uri.UnescapeDataString(path);

    [Fact]
    public async Task Header_row_renders_filter_icon_only_for_data_columns()
    {
        await using var ctx = Context(new SalesOrderInteractionTests.FakeSalesApi());
        var cut = await RenderListAsync(ctx);

        var fields = cut.FindAll("[data-col-filter]").Select(x => x.GetAttribute("data-col-filter")).ToList();
        Assert.Equal(["orderNumber", "customerId", "groupId", "orderDate", "totalQuantity", "statusId"], fields);
        var actionsHeader = cut.FindAll("th").Single(th => th.TextContent.Contains("اقدامات", StringComparison.Ordinal));
        Assert.Empty(actionsHeader.QuerySelectorAll("[data-col-filter]"));
        // آیکن فیلتر داخل همان سلول هدر کنار عنوان (نه ردیف جدا/بیرون گرید)
        var numberHeader = cut.FindAll("th").Single(th => th.TextContent.Contains("شماره سفارش", StringComparison.Ordinal));
        Assert.NotNull(numberHeader.QuerySelector("[data-col-filter='orderNumber']"));
    }

    [Fact]
    public async Task Number_header_filter_applies_contains_page_one_and_shares_state_with_outer_filter()
    {
        var api = new SalesOrderInteractionTests.FakeSalesApi();
        await using var ctx = Context(api);
        var cut = await RenderListAsync(ctx);

        await cut.InvokeAsync(() => cut.Find("[data-col-filter='orderNumber']").Click());
        cut.WaitForState(() => cut.FindAll("[data-filter-popup='orderNumber']").Count == 1);
        // کلیک آیکن/پاپ‌آپ نباید sort را عوض کند
        Assert.Empty(cut.FindAll("th [aria-sort='ascending'], th [aria-sort='descending']"));
        cut.Find("[data-filter-value]").Input("۰۵۲۶۸");
        await cut.InvokeAsync(() => cut.Find("[data-filter-apply]").Click());

        cut.WaitForState(() => api.Paths.Any(p => Decoded(p).Contains("filters=orderNumber:contains:05268", StringComparison.Ordinal) && p.Contains("page=1", StringComparison.Ordinal)));
        cut.WaitForState(() => cut.FindAll("[data-col-filter='orderNumber']").Count == 1 && cut.FindAll("[data-col-filter='orderNumber']")[0].GetAttribute("data-filter-active") == "true");
        cut.WaitForState(() => cut.FindAll("[data-filter-active-count]").Count == 1);
        Assert.Empty(cut.FindAll("[data-filter-popup='orderNumber']"));

        // پاک‌کردن با دکمهٔ inner popup
        await cut.InvokeAsync(() => cut.Find("[data-col-filter='orderNumber']").Click());
        cut.WaitForState(() => cut.FindAll("[data-filter-clear]").Count == 1);
        await cut.InvokeAsync(() => cut.Find("[data-filter-clear]").Click());
        cut.WaitForState(() => cut.FindAll("[data-col-filter='orderNumber']").Count == 1 && cut.FindAll("[data-col-filter='orderNumber']")[0].GetAttribute("data-filter-active") == "false");
        var paths = api.Paths.Select(Decoded).ToList();
        Assert.DoesNotContain("filters=orderNumber", paths.Last());
    }

    [Fact]
    public async Task Decimal_header_filter_validates_and_sends_between_on_total_quantity()
    {
        var api = new SalesOrderInteractionTests.FakeSalesApi();
        await using var ctx = Context(api);
        var cut = await RenderListAsync(ctx);

        await cut.InvokeAsync(() => cut.Find("[data-col-filter='totalQuantity']").Click());
        cut.WaitForState(() => cut.FindAll("[data-filter-popup='totalQuantity']").Count == 1);
        await cut.InvokeAsync(() => cut.Find("[data-filter-op='between']").Click());
        cut.WaitForState(() => cut.FindAll("[data-filter-value2]").Count == 1);
        cut.Find("[data-filter-value]").Input("۵");
        cut.Find("[data-filter-value2]").Input("۲");
        await cut.InvokeAsync(() => cut.Find("[data-filter-apply]").Click());
        cut.WaitForState(() => cut.FindAll("[data-filter-apply-error]").Count == 1 && cut.FindAll("[data-filter-apply-error]")[0].TextContent.Contains("ابتدای بازه", StringComparison.Ordinal));
        Assert.DoesNotContain(api.Paths.Select(Decoded), p => p.Contains("totalQuantity", StringComparison.Ordinal));

        cut.Find("[data-filter-value]").Input("۲");
        cut.Find("[data-filter-value2]").Input("۵");
        await cut.InvokeAsync(() => cut.Find("[data-filter-apply]").Click());
        cut.WaitForState(() => api.Paths.Any(p => Decoded(p).Contains("filters=totalQuantity:between:2|5", StringComparison.Ordinal)));
        Assert.Empty(cut.FindAll("[data-filter-apply-error]"));
    }

    [Fact]
    public async Task Lookup_header_filter_uses_server_facets_with_labels_and_keeps_group_labels_usable()
    {
        var api = new SalesOrderInteractionTests.FakeSalesApi();
        await using var ctx = Context(api);
        var cut = await RenderListAsync(ctx);

        await cut.InvokeAsync(() => cut.Find("[data-col-filter='customerId']").Click());
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("[data-facet-item]")));
        var option = cut.Find("[data-facet-item='20001']");
        Assert.Contains("مشتری آزمایشی", option.TextContent);
        await cut.InvokeAsync(() => option.Click());
        await cut.InvokeAsync(() => cut.Find("[data-filter-apply]").Click());
        cut.WaitForState(() => api.Paths.Any(p => Decoded(p).Contains("filters=customerId:equals:20001", StringComparison.Ordinal)));
        cut.WaitForState(() => cut.FindAll("[data-col-filter='customerId']").Count == 1 && cut.FindAll("[data-col-filter='customerId']")[0].GetAttribute("data-filter-active") == "true");

        // گروه: شناسهٔ خام نمایش داده نشود؛ برچسب از lookup گروه‌ها می‌آید
        api.OrderRows.Add(new SalesOrderListRow(67892, "052680002", 20001, "مشتری آزمایشی", 997, new DateOnly(2026, 12, 14), 1, 4));
        await cut.InvokeAsync(() => cut.Find("[data-col-filter='groupId']").Click());
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("[data-facet-item]")));
        Assert.Contains("گروه اصلی — G-۰۱", cut.Find("[data-facet-item='997']").TextContent);
    }

    [Fact]
    public async Task Saved_view_captures_and_restores_canonical_column_filters_and_clear_all_resets()
    {
        var api = new SalesOrderInteractionTests.FakeSalesApi();
        var store = new InMemoryGridViewStore();
        await using var ctx = Context(api, store);
        var cut = await RenderListAsync(ctx);

        await cut.InvokeAsync(() => cut.Find("[data-col-filter='statusId']").Click());
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("[data-facet-item]")));
        await cut.InvokeAsync(() => cut.Find("[data-facet-item='1']").Click());
        await cut.InvokeAsync(() => cut.Find("[data-filter-apply]").Click());
        cut.WaitForState(() => api.Paths.Any(p => Decoded(p).Contains("statusId:equals:1", StringComparison.Ordinal)));

        cut.Find("[data-grid-save-view]").Click();
        cut.WaitForState(() => cut.FindAll("[data-save-view-panel]").Count == 1);
        cut.Find("[data-save-view-panel] input").Input("نمای فیلتردار");
        await cut.InvokeAsync(() => cut.Find("[data-view-save-confirm]").Click());
        cut.WaitForState(() => cut.FindAll("[data-grid-view='نمای فیلتردار']").Count == 1);
        var saved = Assert.Single(await store.GetAsync("sales-order-list"));
        Assert.NotNull(saved.Filters);
        Assert.Equal("statusId:equals:1", saved.Filters!["filters"]);

        // پاک‌کردن همهٔ فیلترها
        cut.WaitForState(() => cut.FindAll("[data-filter-clear-all]").Count == 1);
        await cut.InvokeAsync(() => cut.Find("[data-filter-clear-all]").Click());
        cut.WaitForState(() => cut.FindAll("[data-filter-active-count]").Count == 0);
        cut.WaitForState(() => cut.FindAll("[data-col-filter='statusId']").Count == 1 && cut.FindAll("[data-col-filter='statusId']")[0].GetAttribute("data-filter-active") == "false");

        // اعمال نمای ذخیره‌شده فیلتر canonical را برمی‌گرداند
        await cut.InvokeAsync(() => cut.Find("[data-grid-view='نمای فیلتردار']").Click());
        cut.WaitForState(() => cut.FindAll("[data-col-filter='statusId']").Count == 1 && cut.FindAll("[data-col-filter='statusId']")[0].GetAttribute("data-filter-active") == "true");
        Assert.Contains(api.Paths, p => Decoded(p).Contains("filters=statusId:equals:1", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Export_loads_all_pages_with_the_same_canonical_filter_state()
    {
        var api = new SalesOrderInteractionTests.FakeSalesApi();
        await using var ctx = Context(api);
        var cut = await RenderListAsync(ctx);

        await cut.InvokeAsync(() => cut.Find("[data-col-filter='statusId']").Click());
        cut.WaitForState(() => cut.FindAll("[data-facet-item='1']").Count == 1);
        await cut.InvokeAsync(() => cut.Find("[data-facet-item='1']").Click());
        await cut.InvokeAsync(() => cut.Find("[data-filter-apply]").Click());
        cut.WaitForState(() => api.Paths.Any(p => Decoded(p).Contains("filters=statusId:equals:1", StringComparison.Ordinal)));

        await cut.InvokeAsync(() => cut.Find("[data-export-excel]").Click());
        cut.WaitForState(() => api.Paths.Any(p => p.Contains("pageSize=100", StringComparison.Ordinal)
            && Decoded(p).Contains("filters=statusId:equals:1", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task Legacy_saved_view_without_filters_key_still_restores_into_canonical_column_filters()
    {
        var api = new SalesOrderInteractionTests.FakeSalesApi();
        var store = new InMemoryGridViewStore();
        await store.SaveAsync("sales-order-list", new ErpGridView("نمای قدیمی", [], "OrderNumber", false,
            new Dictionary<string, string>
            {
                ["orderNumber"] = "0526",
                ["customerId"] = "20001",
                ["dateFrom"] = "2026-12-01",
                ["dateTo"] = "2026-12-13"
            }, 0, "sales-order-list", []));
        await using var ctx = Context(api, store);
        var cut = await RenderListAsync(ctx);
        await cut.InvokeAsync(() => cut.Find("[data-grid-save-view]").Click());
        cut.WaitForState(() => cut.FindAll("[data-grid-view='نمای قدیمی']").Count == 1);

        await cut.InvokeAsync(() => cut.Find("[data-grid-view='نمای قدیمی']").Click());
        cut.WaitForState(() => api.Paths.Any(p => Decoded(p).Contains("filters=orderNumber:contains:0526;customerId:equals:20001;orderDate:between:2026-12-01|2026-12-13", StringComparison.Ordinal)));
        cut.WaitForState(() => cut.FindAll("[data-filter-active-count]").Count == 1);
        Assert.Equal("true", cut.FindAll("[data-col-filter='orderDate']")[0].GetAttribute("data-filter-active"));
    }

    [Fact]
    public async Task Group_facet_label_falls_back_honestly_when_group_lookup_has_no_name()
    {
        var api = new SalesOrderInteractionTests.FakeSalesApi();
        api.OrderRows.Clear();
        api.OrderRows.Add(new SalesOrderListRow(67901, "052680003", 20001, "مشتری آزمایشی", 555, new DateOnly(2026, 12, 14), 1, 2));
        await using var ctx = Context(api);
        var cut = await RenderListAsync(ctx);

        await cut.InvokeAsync(() => cut.Find("[data-col-filter='groupId']").Click());
        cut.WaitForState(() => cut.FindAll("[data-facet-item='555']").Count == 1);
        var text = cut.Find("[data-facet-item='555']").TextContent;
        Assert.Contains("گروه 555", text);
        Assert.Contains("نام گروه در فهرست در دسترس نیست", text);
    }

    [Fact]
    public async Task Outer_duplicate_filter_panel_is_removed_and_clear_all_lives_in_toolbar_only()
    {
        await using var ctx = Context(new SalesOrderInteractionTests.FakeSalesApi());
        var cut = await RenderListAsync(ctx);

        Assert.Empty(cut.FindAll(".sales-list-filters"));
        Assert.Empty(cut.FindAll(".sales-filter-number, .sales-filter-customer, .sales-filter-group"));
        Assert.Empty(cut.FindAll("[data-search], [data-clear]"));
        Assert.Equal(6, cut.FindAll("[data-col-filter]").Count);
        // پاک‌کردن همه فقط وقتی فیلتری فعال است و داخل toolbar است
        Assert.Empty(cut.FindAll("[data-filter-clear-all]"));
        Assert.NotNull(cut.Find("[data-grid-toolbar] [data-grid-save-view]"));
        Assert.Equal("تنظیمات ذخیره‌شدهٔ جدول", cut.Find("[data-grid-save-view]").TextContent.Trim());

        await cut.InvokeAsync(() => cut.Find("[data-col-filter='statusId']").Click());
        cut.WaitForState(() => cut.FindAll("[data-facet-item='1']").Count == 1);
        await cut.InvokeAsync(() => cut.Find("[data-facet-item='1']").Click());
        await cut.InvokeAsync(() => cut.Find("[data-filter-apply]").Click());
        cut.WaitForState(() => cut.FindAll("[data-filter-clear-all]").Count == 1);
        Assert.NotNull(cut.Find("[data-grid-toolbar] [data-filter-clear-all]"));
    }

    [Fact]
    public async Task Saved_views_tool_is_closed_by_default_and_its_failure_stays_inside_the_tool_with_retry()
    {
        var api = new SalesOrderInteractionTests.FakeSalesApi();
        var store = new FlakyGridViewStore { Failures = 1 };
        await using var ctx = Context(api, store);
        var cut = await RenderListAsync(ctx);

        // خطای بارگذاری نما نباید گرید/فیلتر/خروجی را مختل کند و نباید بنر دائمی باشد
        cut.WaitForState(() => store.Failures > 0);
        Assert.NotEmpty(cut.FindAll("tbody tr"));
        Assert.Empty(cut.FindAll("[data-view-error]"));
        Assert.Empty(cut.FindAll("[data-views-error]"));
        Assert.Empty(cut.FindAll("[data-saved-views-panel]"));

        await cut.InvokeAsync(() => cut.Find("[data-col-filter='statusId']").Click());
        cut.WaitForState(() => cut.FindAll("[data-facet-item='1']").Count == 1);
        await cut.InvokeAsync(() => cut.Find("[data-facet-item='1']").Click());
        await cut.InvokeAsync(() => cut.Find("[data-filter-apply]").Click());
        cut.WaitForState(() => api.Paths.Any(p => Decoded(p).Contains("filters=statusId:equals:1", StringComparison.Ordinal)));

        // جدول/خروجی مستقل از preference: حتی هنگام خطای ذخیره‌سازی نماها، export همان state را می‌گیرد
        await cut.InvokeAsync(() => cut.Find("[data-export-excel]").Click());
        cut.WaitForState(() => api.Paths.Any(p => p.Contains("pageSize=100", StringComparison.Ordinal)
            && Decoded(p).Contains("filters=statusId:equals:1", StringComparison.Ordinal)));

        // خطا و retry فقط در بخش تنظیمات ذخیره‌شده
        await cut.InvokeAsync(() => cut.Find("[data-grid-save-view]").Click());
        cut.WaitForState(() => cut.FindAll("[data-saved-views-panel]").Count == 1);
        cut.WaitForState(() => cut.FindAll("[data-views-error]").Count == 1);
        Assert.Single(cut.FindAll("[data-views-retry]"));
        Assert.Empty(cut.FindAll("[data-filter-popup]"));

        store.Failures = 0;
        store.Views.Add(new Components.ErpGridView("نمای بازیابی", [], null, false,
            new Dictionary<string, string> { ["filters"] = "statusId:equals:1" }, 0, "sales-order-list", []));
        await cut.InvokeAsync(() => cut.Find("[data-views-retry]").Click());
        cut.WaitForState(() => cut.FindAll("[data-grid-view='نمای بازیابی']").Count == 1);
        cut.WaitForState(() => cut.FindAll("[data-views-error]").Count == 0);
        Assert.NotEmpty(cut.FindAll("tbody tr"));
    }


    [Fact]
    public async Task Saved_view_save_failure_stays_inside_the_tool_and_grid_stays_usable()
    {
        var api = new SalesOrderInteractionTests.FakeSalesApi();
        var store = new FlakyGridViewStore(); // GetAsync succeeds (empty), SaveAsync throws
        await using var ctx = Context(api, store);
        var cut = await RenderListAsync(ctx);

        await cut.InvokeAsync(() => cut.Find("[data-grid-save-view]").Click());
        cut.WaitForState(() => cut.FindAll("[data-saved-views-panel]").Count == 1);
        cut.Find("[data-saved-views-panel] input").Input("نمای خطادار");
        await cut.InvokeAsync(() => cut.Find("[data-view-save-confirm]").Click());
        cut.WaitForState(() => cut.FindAll("[data-views-error]").Count == 1);
        Assert.Empty(cut.FindAll("[data-view-error]"));
        Assert.NotEmpty(cut.FindAll("tbody tr"));
        Assert.Single(cut.FindAll("[data-views-retry]"));

        await cut.InvokeAsync(() => cut.Find("[data-col-filter='orderNumber']").Click());
        cut.WaitForState(() => cut.FindAll("[data-filter-popup='orderNumber']").Count == 1);
        cut.Find("[data-filter-value]").Input("0526");
        await cut.InvokeAsync(() => cut.Find("[data-filter-apply]").Click());
        cut.WaitForState(() => api.Paths.Any(p => Decoded(p).Contains("filters=orderNumber:contains:0526", StringComparison.Ordinal)));
    }

    private sealed class FlakyGridViewStore : IErpGridViewStore
    {
        public int Failures;
        public List<Components.ErpGridView> Views { get; } = [];
        public Task<IReadOnlyList<Components.ErpGridView>> GetAsync(string gridKey, CancellationToken cancellationToken = default)
        {
            if (Failures > 0) return Task.FromException<IReadOnlyList<Components.ErpGridView>>(new InvalidOperationException("server error"));
            return Task.FromResult<IReadOnlyList<Components.ErpGridView>>(Views.ToList());
        }
        public Task<Components.ErpGridView> SaveAsync(string gridKey, Components.ErpGridView view, CancellationToken cancellationToken = default) =>
            Task.FromException<Components.ErpGridView>(new InvalidOperationException("server error"));
        public Task DeleteAsync(int id, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
