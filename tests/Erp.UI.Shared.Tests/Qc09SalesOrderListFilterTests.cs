using Bunit;
using Erp.Contracts.Sales;
using Erp.Contracts.Ui;
using Erp.UI.Shared.Components;
using Erp.UI.Shared.Sales;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Extensions;
using MudBlazor.Services;

namespace Erp.UI.Shared.Tests;

/// <summary>Regression coverage for QC09: list customer/group filters must be real type-ahead lookups.</summary>
public sealed class Qc09SalesOrderListFilterTests
{
    private static BunitContext Context(ISalesApi api, IUiPreferencesApi? prefs = null)
    {
        var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddMudServices();
        ctx.Services.AddSingleton(api);
        if (prefs is not null)
        {
            ctx.Services.AddSingleton(prefs);
            ctx.Services.AddSingleton<IErpGridViewStore, RemoteGridViewStore>();
        }
        return ctx;
    }

    private static async Task<IRenderedComponent<SalesOrderListWindow>> RenderListAsync(BunitContext ctx)
    {
        var cut = ctx.Render<SalesOrderListWindow>();
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("tbody tr")));
        return cut;
    }

    private static IRenderedComponent<MudAutocomplete<SalesLookup>> Filter(
        IRenderedComponent<SalesOrderListWindow> cut, string label) =>
        cut.FindComponents<MudAutocomplete<SalesLookup>>().Single(x => x.Instance.Label == label);

    [Fact]
    public async Task List_filters_are_editable_typeahead_searching_name_code_and_persian_digits()
    {
        await using var ctx = Context(new SalesOrderInteractionTests.FakeSalesApi());
        var cut = await RenderListAsync(ctx);

        Assert.Empty(cut.FindComponents<MudSelect<long?>>());
        var customer = Filter(cut, "مشتری");
        var group = Filter(cut, "گروه کالا");
        Assert.Null(customer.Instance.MaxItems);
        Assert.Null(group.Instance.MaxItems);
        Assert.False(customer.Find("input").HasAttribute("readonly"));
        Assert.NotEqual("none", customer.Find("input").GetAttribute("aria-autocomplete"));

        Assert.Single((await customer.Instance.SearchFunc!("آزمایشی", default)!)!);
        Assert.Single((await customer.Instance.SearchFunc!("c-۰۱", default)!)!);
        Assert.Single((await group.Instance.SearchFunc!("G-۰۱", default)!)!);
        Assert.Empty((await customer.Instance.SearchFunc!("ناموجود", default)!)!);
    }

    [Fact]
    public async Task Selecting_by_typed_name_and_code_sends_real_ids_and_clear_reset_remove_them()
    {
        var api = new SalesOrderInteractionTests.FakeSalesApi();
        await using var ctx = Context(api);
        var provider = ctx.Render<MudPopoverProvider>();
        var cut = await RenderListAsync(ctx);
        var customer = Filter(cut, "مشتری");
        var group = Filter(cut, "گروه کالا");

        customer.Find("input").Input("آزمایشی");
        provider.WaitForAssertion(() => Assert.Single(provider.FindAll(".mud-list-item")));
        await cut.InvokeAsync(() => provider.Find(".mud-list-item").Click());
        cut.WaitForAssertion(() => Assert.Equal("مشتری آزمایشی — C-۰۱", Filter(cut, "مشتری").Find("input").GetAttribute("value")));

        group.Find("input").Input("G-۰۱");
        provider.WaitForAssertion(() => Assert.Single(provider.FindAll(".mud-list-item")));
        await cut.InvokeAsync(() => provider.Find(".mud-list-item").Click());
        cut.WaitForAssertion(() => Assert.Equal("گروه اصلی — G-۰۱", Filter(cut, "گروه کالا").Find("input").GetAttribute("value")));

        await cut.InvokeAsync(() => cut.Find("[data-search]").Click());
        cut.WaitForAssertion(() => Assert.Contains(api.Paths, p =>
            p.StartsWith("/api/sales/orders?", StringComparison.Ordinal)
            && p.Contains("customerId=20001", StringComparison.Ordinal)
            && p.Contains("headerProductGroupId=997", StringComparison.Ordinal)));

        await cut.InvokeAsync(() => customer.Instance.ClearAsync());
        cut.WaitForAssertion(() => Assert.Equal("", customer.Find("input").GetAttribute("value")));
        await cut.InvokeAsync(() => cut.Find("[data-search]").Click());
        cut.WaitForAssertion(() => Assert.Contains(api.Paths, p =>
            p.StartsWith("/api/sales/orders?", StringComparison.Ordinal)
            && !p.Contains("customerId=", StringComparison.Ordinal)
            && p.Contains("headerProductGroupId=997", StringComparison.Ordinal)));

        await cut.InvokeAsync(() => cut.FindAll("button").Single(b => b.TextContent.Contains("پاک‌کردن", StringComparison.Ordinal)).Click());
        cut.WaitForAssertion(() => Assert.Contains(api.Paths, p =>
            p.StartsWith("/api/sales/orders?", StringComparison.Ordinal)
            && !p.Contains("customerId=", StringComparison.Ordinal)
            && !p.Contains("headerProductGroupId=", StringComparison.Ordinal)));
        Assert.Equal("", Filter(cut, "گروه کالا").Find("input").GetAttribute("value"));
    }

    [Fact]
    public async Task Free_text_after_selection_never_applies_the_previous_id()
    {
        var api = new SalesOrderInteractionTests.FakeSalesApi();
        await using var ctx = Context(api);
        var provider = ctx.Render<MudPopoverProvider>();
        var cut = await RenderListAsync(ctx);
        var customer = Filter(cut, "مشتری");
        var group = Filter(cut, "گروه کالا");

        customer.Find("input").Input("C-01");
        provider.WaitForAssertion(() => Assert.Single(provider.FindAll(".mud-list-item")));
        await cut.InvokeAsync(() => provider.Find(".mud-list-item").Click());
        cut.WaitForAssertion(() => Assert.Equal("مشتری آزمایشی — C-۰۱", Filter(cut, "مشتری").Find("input").GetAttribute("value")));
        group.Find("input").Input("G-01");
        provider.WaitForAssertion(() => Assert.Single(provider.FindAll(".mud-list-item")));
        await cut.InvokeAsync(() => provider.Find(".mud-list-item").Click());
        cut.WaitForAssertion(() => Assert.Equal("گروه اصلی — G-۰۱", Filter(cut, "گروه کالا").Find("input").GetAttribute("value")));

        customer.Find("input").Input("ناموجود-xyz");
        provider.WaitForAssertion(() => Assert.Empty(provider.FindAll(".mud-list-item")));
        group.Find("input").Input("ناموجود-abc");
        provider.WaitForAssertion(() => Assert.Empty(provider.FindAll(".mud-list-item")));

        await cut.InvokeAsync(() => cut.Find("[data-search]").Click());
        cut.WaitForAssertion(() => Assert.Contains(api.Paths, p =>
            p.StartsWith("/api/sales/orders?", StringComparison.Ordinal)
            && !p.Contains("customerId=20001", StringComparison.Ordinal)
            && !p.Contains("headerProductGroupId=997", StringComparison.Ordinal)));

        // Reset must also clear free-text typing even when no id is currently selected.
        await cut.InvokeAsync(() => cut.FindAll("button").Single(b => b.TextContent.Contains("پاک‌کردن", StringComparison.Ordinal)).Click());
        cut.WaitForAssertion(() => Assert.Equal("", Filter(cut, "مشتری").Find("input").GetAttribute("value")));
        Assert.Equal("", Filter(cut, "گروه کالا").Find("input").GetAttribute("value"));
    }

    [Fact]
    public async Task No_match_typing_shows_explicit_lookup_template()
    {
        await using var ctx = Context(new SalesOrderInteractionTests.FakeSalesApi());
        var provider = ctx.Render<MudPopoverProvider>();
        var cut = await RenderListAsync(ctx);
        var customer = Filter(cut, "مشتری");

        customer.Find("input").Input("zzzz");
        provider.WaitForAssertion(() => Assert.Contains("مشتری یافت نشد", provider.Markup));
        Assert.Empty(provider.FindAll(".mud-list-item"));
    }

    [Fact]
    public async Task Saved_view_writes_customer_and_group_ids_and_rehydrates_their_selection()
    {
        var api = new SalesOrderInteractionTests.FakeSalesApi();
        var prefs = new UiPreferencesClientTests.FakeUiPreferencesApi();
        await using var ctx = Context(api, prefs);
        var cut = await RenderListAsync(ctx);
        var customer = Filter(cut, "مشتری");
        var group = Filter(cut, "گروه کالا");
        await cut.InvokeAsync(() => customer.Instance.ValueChanged.InvokeAsync(new SalesLookup(20001, "مشتری آزمایشی", "C-01")));
        await cut.InvokeAsync(() => group.Instance.ValueChanged.InvokeAsync(new SalesLookup(997, "گروه اصلی", "G-01")));

        cut.Find("[data-grid-save-view]").Click();
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("[data-save-view-panel]")));
        cut.Find("[data-save-view-panel] input").Input("فیلتر QC09");
        await cut.InvokeAsync(() => cut.Find("[data-view-save-confirm]").Click());
        cut.WaitForAssertion(() => Assert.Single(prefs.Views));
        var saved = Assert.Single(prefs.Views);
        Assert.Equal("20001", saved.Filters!["customerId"]);
        Assert.Equal("997", saved.Filters["groupId"]);

        var reloadedApi = new SalesOrderInteractionTests.FakeSalesApi();
        await using var ctx2 = Context(reloadedApi, prefs);
        var cut2 = ctx2.Render<SalesOrderListWindow>();
        cut2.WaitForAssertion(() => Assert.NotEmpty(cut2.FindAll("[data-grid-view='فیلتر QC09']")));
        await cut2.InvokeAsync(() => cut2.Find("[data-grid-view='فیلتر QC09']").Click());
        cut2.WaitForAssertion(() => Assert.Equal("مشتری آزمایشی — C-۰۱", Filter(cut2, "مشتری").Find("input").GetAttribute("value")));
        Assert.Equal("گروه اصلی — G-۰۱", Filter(cut2, "گروه کالا").Find("input").GetAttribute("value"));
        cut2.WaitForAssertion(() => Assert.Contains(reloadedApi.Paths, p =>
            p.StartsWith("/api/sales/orders?", StringComparison.Ordinal)
            && p.Contains("customerId=20001", StringComparison.Ordinal)
            && p.Contains("headerProductGroupId=997", StringComparison.Ordinal)));
    }
}
