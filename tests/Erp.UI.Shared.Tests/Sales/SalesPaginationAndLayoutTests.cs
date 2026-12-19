using Bunit;
using Erp.Contracts.Sales;
using Erp.Contracts.Ui;
using Erp.UI.Shared.Components;
using Erp.UI.Shared.Sales;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;

namespace Erp.UI.Shared.Tests;

/// <summary>ERP-074: always-visible Persian pagination footer, page clamp, compact actions and independent notices.</summary>
public sealed class SalesPaginationAndLayoutTests
{
    private static BunitContext Context(ISalesApi api, IUiPreferencesApi? prefs = null)
    {
        var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddMudServices();
        ctx.Services.AddSingleton(api);
        if (prefs is not null) ctx.Services.AddSingleton(prefs);
        return ctx;
    }

    private static SalesOrderInteractionTests.FakeSalesApi ApiWithRows(int count)
    {
        var api = new SalesOrderInteractionTests.FakeSalesApi();
        api.OrderRows.Clear();
        for (var i = 1; i <= count; i++)
            api.OrderRows.Add(new SalesOrderListRow(i, $"05274{i:0000}", 20001, $"مشتری {i}", 997, new DateOnly(2026, 12, 1).AddDays(i % 28), i % 5 == 0 ? 2 : 1, i));
        return api;
    }

    private static async Task<IRenderedComponent<SalesOrderListWindow>> RenderListAsync(BunitContext ctx)
    {
        var cut = ctx.Render<SalesOrderListWindow>();
        cut.WaitForState(() => cut.FindAll("tbody tr").Count > 0);
        cut.WaitForState(() => cut.FindAll("[data-grid-footer]").Count == 1);
        return cut;
    }

    private static string Decoded(string path) => Uri.UnescapeDataString(path);

    private static void WaitSummary(IRenderedComponent<SalesOrderListWindow> cut, string expected) =>
        cut.WaitForState(() => cut.FindAll("[data-page-summary]").Count == 1 && cut.FindAll("[data-page-summary]")[0].TextContent.Trim() == expected);

    private static void WaitCount(IRenderedComponent<SalesOrderListWindow> cut, string expected) =>
        cut.WaitForState(() => cut.FindAll("[data-count-summary]").Count == 1 && cut.FindAll("[data-count-summary]")[0].TextContent.Trim() == expected);

    // ---------- pure footer component: single page / zero / ellipsis ----------

    [Fact]
    public void Footer_component_shows_persian_single_page_and_zero_result_states()
    {
        using var ctx = new BunitContext();
        var single = ctx.Render<ErpGridPager>(p => p.Add(x => x.TotalItems, 5).Add(x => x.PageIndex, 0).Add(x => x.PageSize, 20));
        Assert.Equal("صفحهٔ ۱ از ۱", single.Find("[data-page-summary]").TextContent.Trim());
        Assert.Equal("۱ تا ۵ از ۵ مورد", single.Find("[data-count-summary]").TextContent.Trim());
        Assert.True(single.Find("[data-page-prev]").HasAttribute("disabled"));
        Assert.True(single.Find("[data-page-next]").HasAttribute("disabled"));
        Assert.Single(single.FindAll("[data-page]"));

        var zero = ctx.Render<ErpGridPager>(p => p.Add(x => x.TotalItems, 0).Add(x => x.PageIndex, 0).Add(x => x.PageSize, 20));
        Assert.Equal("صفحهٔ ۰ از ۰", zero.Find("[data-page-summary]").TextContent.Trim());
        Assert.Equal("۰ مورد", zero.Find("[data-count-summary]").TextContent.Trim());
        Assert.Empty(zero.FindAll("[data-page]"));
        Assert.True(zero.Find("[data-page-prev]").HasAttribute("disabled"));
        Assert.True(zero.Find("[data-page-next]").HasAttribute("disabled"));
    }

    [Fact]
    public void Footer_component_uses_ellipsis_for_many_pages()
    {
        using var ctx = new BunitContext();
        // 205 items / 20 = 11 pages, current page 6 → 1 … 5 6 7 … 11
        var cut = ctx.Render<ErpGridPager>(p => p.Add(x => x.TotalItems, 205).Add(x => x.PageIndex, 5).Add(x => x.PageSize, 20));
        Assert.Equal("صفحهٔ ۶ از ۱۱", cut.Find("[data-page-summary]").TextContent.Trim());
        Assert.Equal("۱۰۱ تا ۱۲۰ از ۲۰۵ مورد", cut.Find("[data-count-summary]").TextContent.Trim());
        Assert.Equal(2, cut.FindAll("[data-page-ellipsis]").Count);
        var pages = cut.FindAll("[data-page]").Select(x => x.GetAttribute("data-page")).ToList();
        Assert.Equal(["1", "5", "6", "7", "11"], pages);
        Assert.Equal("page", cut.Find("[data-page='6']").GetAttribute("aria-current"));
        Assert.False(cut.Find("[data-page-prev]").HasAttribute("disabled"));
        Assert.False(cut.Find("[data-page-next]").HasAttribute("disabled"));
    }

    // ---------- window integration with >100 disposable fixture ----------

    [Fact]
    public async Task Footer_navigation_pages_and_page_size_work_with_more_than_100_rows()
    {
        var api = ApiWithRows(105);
        await using var ctx = Context(api);
        var cut = await RenderListAsync(ctx);

        WaitSummary(cut, "صفحهٔ ۱ از ۶");
        WaitCount(cut, "۱ تا ۲۰ از ۱۰۵ مورد");
        Assert.Equal(20, cut.FindAll("tbody tr").Count);
        Assert.True(cut.Find("[data-page-prev]").HasAttribute("disabled"));
        Assert.Equal(["1", "2", "3", "4", "5", "6"], cut.FindAll("[data-page]").Select(x => x.GetAttribute("data-page")).ToList());

        await cut.InvokeAsync(() => cut.Find("[data-page-next]").Click());
        WaitSummary(cut, "صفحهٔ ۲ از ۶");
        WaitCount(cut, "۲۱ تا ۴۰ از ۱۰۵ مورد");
        Assert.Contains(api.Paths, p => p.Contains("page=2", StringComparison.Ordinal) && p.Contains("pageSize=20", StringComparison.Ordinal));

        await cut.InvokeAsync(() => cut.Find("[data-page='6']").Click());
        WaitSummary(cut, "صفحهٔ ۶ از ۶");
        WaitCount(cut, "۱۰۱ تا ۱۰۵ از ۱۰۵ مورد");
        cut.WaitForState(() => cut.FindAll("tbody tr").Count == 5);
        Assert.True(cut.Find("[data-page-next]").HasAttribute("disabled"));

        await cut.InvokeAsync(() => cut.Find("[data-page-prev]").Click());
        WaitSummary(cut, "صفحهٔ ۵ از ۶");

        await cut.InvokeAsync(() => cut.Find("[data-page-size]").Change("50"));
        WaitSummary(cut, "صفحهٔ ۱ از 3".Replace("3", "۳"));
        WaitCount(cut, "۱ تا ۵۰ از ۱۰۵ مورد");
        Assert.Contains(api.Paths, p => p.Contains("page=1", StringComparison.Ordinal) && p.Contains("pageSize=50", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Filter_application_resets_to_first_page_and_zero_results_show_clear_footer()
    {
        var api = ApiWithRows(105);
        await using var ctx = Context(api);
        var cut = await RenderListAsync(ctx);

        await cut.InvokeAsync(() => cut.Find("[data-page-next]").Click());
        WaitSummary(cut, "صفحهٔ ۲ از ۶");

        await cut.InvokeAsync(() => cut.Find("[data-col-filter='statusId']").Click());
        cut.WaitForState(() => cut.FindAll("[data-facet-item='1']").Count == 1);
        await cut.InvokeAsync(() => cut.Find("[data-facet-item='1']").Click());
        await cut.InvokeAsync(() => cut.Find("[data-filter-apply]").Click());
        cut.WaitForState(() => api.Paths.Any(p => Decoded(p).Contains("filters=statusId:equals:1", StringComparison.Ordinal)));
        var filteredLoad = api.Paths.Last(p => Decoded(p).Contains("filters=statusId:equals:1", StringComparison.Ordinal));
        Assert.Contains("page=1", filteredLoad);
        WaitSummary(cut, "صفحهٔ ۱ از ۶");

        // صفر نتیجه: سرویس با فیلتر فعال هیچ ردیفی برنمی‌گرداند
        api.OrdersOverride = path => Decoded(path).Contains("filters=", StringComparison.Ordinal) ? new SalesOrderPage([], 0, 1, 20) : null;
        await cut.InvokeAsync(() => cut.Find("[data-filter-clear-all]").Click());
        cut.WaitForState(() => cut.FindAll("[data-filter-active-count]").Count == 0);
        // اعمال دوبارهٔ همان فیلتر با override صفرنتیجه
        api.OrdersOverride = path => Decoded(path).Contains("filters=statusId:equals:1", StringComparison.Ordinal) ? new SalesOrderPage([], 0, 1, 20) : null;
        await cut.InvokeAsync(() => cut.Find("[data-col-filter='statusId']").Click());
        cut.WaitForState(() => cut.FindAll("[data-facet-item='1']").Count == 1);
        await cut.InvokeAsync(() => cut.Find("[data-facet-item='1']").Click());
        await cut.InvokeAsync(() => cut.Find("[data-filter-apply]").Click());
        WaitSummary(cut, "صفحهٔ ۰ از ۰");
        WaitCount(cut, "۰ مورد");
        cut.WaitForState(() => cut.FindAll("tbody tr").Count == 0 || cut.FindAll(".erp-grid-empty").Count == 1);
        Assert.Empty(cut.FindAll("[data-page]"));
        Assert.True(cut.Find("[data-page-prev]").HasAttribute("disabled"));
        Assert.True(cut.Find("[data-page-next]").HasAttribute("disabled"));
    }

    [Fact]
    public async Task Deleting_the_only_row_on_the_last_page_clamps_to_previous_valid_page()
    {
        var api = ApiWithRows(101); // 20/page → 6 pages, last page has 1 row
        await using var ctx = Context(api);
        var cut = await RenderListAsync(ctx);

        WaitSummary(cut, "صفحهٔ ۱ از ۶");
        await cut.InvokeAsync(() => cut.Find("[data-page='6']").Click());
        WaitSummary(cut, "صفحهٔ ۶ از ۶");
        WaitCount(cut, "۱۰۱ تا ۱۰۱ از ۱۰۱ مورد");
        cut.WaitForState(() => cut.FindAll("tbody tr").Count == 1);

        await cut.InvokeAsync(() => cut.Find("[data-delete]").Click());
        cut.WaitForState(() => cut.FindAll("[data-confirm-ok]").Count == 1);
        await cut.InvokeAsync(() => cut.Find("[data-confirm-ok]").Click());

        WaitSummary(cut, "صفحهٔ ۵ از ۵");
        WaitCount(cut, "۸۱ تا ۱۰۰ از ۱۰۰ مورد");
        cut.WaitForState(() => cut.FindAll("tbody tr").Count == 20);
        Assert.Contains(api.Paths, p => p.Contains("page=5", StringComparison.Ordinal) && p.Contains("pageSize=20", StringComparison.Ordinal));
        Assert.Contains(api.Paths, p => p.Contains("page=6", StringComparison.Ordinal));
    }

    // ---------- compact row actions ----------

    [Fact]
    public async Task Row_actions_use_compact_menu_with_all_previous_actions()
    {
        var api = ApiWithRows(3);
        await using var ctx = Context(api);
        var cut = await RenderListAsync(ctx);

        var toggle = cut.Find("[data-row-menu-toggle]");
        Assert.Equal("اقدامات ردیف", toggle.GetAttribute("aria-label"));
        Assert.DoesNotContain("open", cut.Find("[data-row-menu]").ClassName);
        await cut.InvokeAsync(() => toggle.Click());
        cut.WaitForState(() => cut.FindAll("[data-row-menu]").Any(x => x?.ClassName?.Contains("open") == true));
        Assert.Equal(3, cut.FindAll("[data-row-menu] [data-edit]").Count);
        Assert.Equal(3, cut.FindAll("[data-row-menu] [data-copy]").Count);
        Assert.Equal(3, cut.FindAll("[data-row-menu] [data-delete]").Count);
        Assert.Equal(3, cut.FindAll("[data-row-menu] [data-history]").Count);
        Assert.Equal(3, cut.FindAll("[data-row-menu] [data-pin]").Count);
    }

    // ---------- pin failure linked to ui schema blocker, independent from delete success ----------

    [Fact]
    public async Task Pin_failure_message_names_ui_schema_blocker_and_survives_delete_success_notice()
    {
        var api = ApiWithRows(5);
        var prefs = new UiPreferencesClientTests.FakeUiPreferencesApi
        {
            PinError = new InvalidOperationException(
                "پین کردن رکورد انجام نشد: تنظیمات ذخیره‌شدهٔ کاربران در پایگاه داده آماده نیست: schema «ui» یا جدول‌های ui.UserGridView / ui.UserPinnedRecord ساخته نشده‌اند؛ اعمال migration تنظیمات کاربران لازم است.")
        };
        await using var ctx = Context(api, prefs);
        var cut = await RenderListAsync(ctx);

        await cut.InvokeAsync(() => cut.Find("[data-pin]").Click());
        cut.WaitForState(() => cut.FindAll("[data-pin-error]").Count == 1);
        var pinText = cut.Find("[data-pin-error]").TextContent;
        Assert.Contains("ui.UserPinnedRecord", pinText);
        Assert.Contains("migration", pinText);
        Assert.Empty(cut.FindAll("[data-list-error]"));

        // پیام موفق delete گروهی نباید خطای مستقل پین را پنهان/پاک کند
        await cut.InvokeAsync(() => cut.FindAll("[data-select]")[0].Change(true));
        cut.WaitForState(() => cut.FindAll("[data-bulk-delete]").Count == 1);
        await cut.InvokeAsync(() => cut.Find("[data-bulk-delete]").Click());
        cut.WaitForState(() => cut.FindAll("[data-bulk-confirm-ok]").Count == 1);
        await cut.InvokeAsync(() => cut.Find("[data-bulk-confirm-ok]").Click());
        cut.WaitForState(() => cut.FindAll("[data-bulk-result]").Count == 1);
        Assert.Contains("حذف گروهی انجام شد", cut.Find("[data-bulk-result]").TextContent);
        Assert.Single(cut.FindAll("[data-pin-error]"));
        Assert.Contains("ui.UserPinnedRecord", cut.Find("[data-pin-error]").TextContent);

        // اعلان موفقیت قابل بستن است و نباید دائمی بماند؛ خطای پین تا بستن/موفقیت بعدی مستقل می‌ماند
        await cut.InvokeAsync(() => cut.Find("[data-notice-close]").Click());
        cut.WaitForState(() => cut.FindAll("[data-bulk-result]").Count == 0);
        Assert.Single(cut.FindAll("[data-pin-error]"));
        await cut.InvokeAsync(() => cut.Find("[data-pin-error-close]").Click());
        cut.WaitForState(() => cut.FindAll("[data-pin-error]").Count == 0);
    }

    [Fact]
    public async Task Success_notice_auto_expires_and_does_not_stay_forever()
    {
        var api = ApiWithRows(4);
        await using var ctx = Context(api);
        var cut = await RenderListAsync(ctx);

        await cut.InvokeAsync(() => cut.FindAll("[data-select]")[0].Change(true));
        cut.WaitForState(() => cut.FindAll("[data-bulk-delete]").Count == 1);
        await cut.InvokeAsync(() => cut.Find("[data-bulk-delete]").Click());
        cut.WaitForState(() => cut.FindAll("[data-bulk-confirm-ok]").Count == 1);
        await cut.InvokeAsync(() => cut.Find("[data-bulk-confirm-ok]").Click());
        cut.WaitForState(() => cut.FindAll("[data-bulk-result]").Count == 1);
        cut.WaitForState(() => cut.FindAll("[data-bulk-result]").Count == 0, TimeSpan.FromSeconds(12));
        Assert.Empty(cut.FindAll("[data-bulk-result]"));
    }
}
