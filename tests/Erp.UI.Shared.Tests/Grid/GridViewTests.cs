using Erp.UI.Shared.Components.Grid;
using System.Linq.Expressions;
using Bunit;
using Erp.UI.Shared.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;

namespace Erp.UI.Shared.Tests;

public sealed class GridViewTests
{
    public sealed record Row(int Id, string Name, decimal Qty);

    private static BunitContext Context(IErpGridViewStore store)
    {
        var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddMudServices();
        ctx.Services.AddSingleton(store);
        return ctx;
    }

    [Fact]
    public async Task Store_is_per_user_and_per_grid_and_supports_delete()
    {
        var store = new InMemoryGridViewStore();
        var saved = await store.SaveAsync("orders", new ErpGridView("نمای من", ["Name"], "OrderNumber", true));
        Assert.Single(await store.GetAsync("orders"));
        Assert.Empty(await store.GetAsync("users"));
        var updated = await store.SaveAsync("orders", new ErpGridView("نمای من", [], "Id", false));
        Assert.Equal(saved.Id, updated.Id);
        Assert.Equal("Id", (await store.GetAsync("orders"))[0].SortProperty);
        await store.DeleteAsync(saved.Id);
        Assert.Empty(await store.GetAsync("orders"));
    }

    [Fact]
    public async Task Grid_saves_named_view_applies_and_deletes_it()
    {
        var store = new InMemoryGridViewStore();
        var rows = new[] { new Row(1, "الف", 1m) };
        var sortDirections = new List<string?>();
        await using var ctx = Context(store);
        var cut = ctx.Render<ErpDataGrid<Row>>(p => p
            .Add(x => x.GridKey, "demo-grid")
            .Add(x => x.ServerData, (GridState<Row> state, CancellationToken _) =>
            {
                sortDirections.Add(state.SortDefinitions.FirstOrDefault()?.SortBy);
                return Task.FromResult(new GridData<Row> { Items = rows, TotalItems = rows.Length });
            }));
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("tbody tr")));
        cut.Find("[data-grid-save-view]").Click();
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("[data-save-view-panel]")));
        cut.Find("[data-save-view-panel] input").Input("نمای فروش من");
        await cut.InvokeAsync(() => cut.Find("[data-view-save-confirm]").Click());
        cut.WaitForAssertion(() => Assert.Single(store.GetAsync("demo-grid").GetAwaiter().GetResult()));
        var saved = (await store.GetAsync("demo-grid")).Single();
        Assert.Equal("نمای فروش من", saved.Name);
        Assert.NotNull(saved.ColumnOrder);
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("[data-grid-view='نمای فروش من']")));
        await cut.InvokeAsync(() => cut.Find("[data-grid-view='نمای فروش من']").Click());
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("[data-grid-view-delete='نمای فروش من']")));
        await cut.InvokeAsync(() => cut.Find("[data-grid-view-delete='نمای فروش من']").Click());
        cut.WaitForAssertion(() => Assert.Empty(store.GetAsync("demo-grid").GetAwaiter().GetResult()));
        Assert.Empty(cut.FindAll("[data-grid-view]"));
    }

    [Fact]
    public async Task Grid_view_captures_hidden_columns_order_filter_and_applies_them()
    {
        var store = new InMemoryGridViewStore();
        var rows = new[] { new Row(1, "الف", 1m), new Row(2, "ب", 2m) };
        IReadOnlyDictionary<string, string>? appliedFilters = null;
        var reloads = 0;
        await using var ctx = Context(store);
        var cut = ctx.Render<ErpDataGrid<Row>>(p => p
            .Add(x => x.GridKey, "config-grid")
            .Add(x => x.Columns, (RenderFragment)(builder =>
            {
                builder.OpenComponent<PropertyColumn<Row, string>>(0);
                builder.AddAttribute(1, "Property", (Expression<Func<Row, string>>)(r => r.Name));
                builder.AddAttribute(2, "Title", "نام");
                builder.CloseComponent();
                builder.OpenComponent<PropertyColumn<Row, decimal>>(3);
                builder.AddAttribute(4, "Property", (Expression<Func<Row, decimal>>)(r => r.Qty));
                builder.AddAttribute(5, "Title", "مقدار");
                builder.CloseComponent();
            }))
            .Add(x => x.CaptureFilters, () => new Dictionary<string, string> { ["name"] = "الف" })
            .Add(x => x.ApplyFilters, filters => { appliedFilters = filters; return Task.CompletedTask; })
            .Add(x => x.ServerData, (GridState<Row> state, CancellationToken _) =>
            {
                reloads++;
                return Task.FromResult(new GridData<Row> { Items = rows, TotalItems = rows.Length });
            }));
        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll("tbody tr").Count));
        cut.Find("[data-grid-columns]").Click();
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("[data-columns-panel]")));
        await cut.InvokeAsync(() => cut.Find("[data-column-visible='مقدار']").Change(false));
        await cut.InvokeAsync(() => cut.Find("[data-column-up='مقدار']").Click());
        cut.Find("[data-grid-save-view]").Click();
        cut.Find("[data-save-view-panel] input").Input("ستون‌های من");
        await cut.InvokeAsync(() => cut.Find("[data-view-save-confirm]").Click());
        var saved = (await store.GetAsync("config-grid")).Single();
        Assert.Equal("ستون‌های من", saved.Name);
        Assert.Contains("prop:Qty", saved.HiddenColumns);
        Assert.Contains("name", saved.Filters!.Keys);
        Assert.Equal("الف", saved.Filters["name"]);
        Assert.NotNull(saved.ColumnOrder);
        var order = saved.ColumnOrder!.ToList();
        Assert.True(order.IndexOf("prop:Qty") < order.IndexOf("prop:Name"));

        var before = reloads;
        await cut.InvokeAsync(() => cut.Find("[data-grid-view='ستون‌های من']").Click());
        cut.WaitForAssertion(() => Assert.Equal(before + 1, reloads));
        Assert.NotNull(appliedFilters);
        Assert.Equal("الف", appliedFilters!["name"]);
        Assert.Null(cut.Find("[data-column-visible='مقدار']").GetAttribute("checked"));
    }

    [Fact]
    public void Legacy_saved_column_entries_map_by_unique_title_and_ignore_unknown_or_ambiguous_titles()
    {
        var columns = new (string Key, string Title)[] { ("prop:Name", "نام"), ("prop:Qty", "مقدار"), ("tpl:dup1", "تکراری"), ("tpl:dup2", "تکراری") };
        Assert.Equal(["prop:Qty", "prop:Name"], ErpGridColumnKeys.MapSavedEntries(["مقدار", "prop:Name", "ناموجود"], columns));
        Assert.Empty(ErpGridColumnKeys.MapSavedEntries(["تکراری"], columns));
        Assert.Equal(["prop:Qty"], ErpGridColumnKeys.MapSavedEntries(["prop:Qty", "prop:Qty"], columns));
        // Mixed old titles + new stable keys: stable key wins, duplicate/unknown legacy titles never guess a column.
        Assert.Equal(["prop:Name", "tpl:dup2", "prop:Qty"], ErpGridColumnKeys.MapSavedEntries(["نام", "تکراری", "tpl:dup2", "title:تکراری", "prop:Qty"], columns));
        Assert.Equal("prop:OrderNumber", ErpGridColumnKeys.Resolve("شماره سفارش", "OrderNumber", null));
        Assert.Equal("stable-actions", ErpGridColumnKeys.Resolve("عملیات", Guid.NewGuid().ToString(), null,
            new Dictionary<string, string> { ["عملیات"] = "stable-actions" }));
        Assert.Equal("title:فاقد‌شناسه", ErpGridColumnKeys.Resolve("فاقد‌شناسه", Guid.NewGuid().ToString(), null));
    }

    [Fact]
    public async Task Saved_view_state_is_isolated_between_grids_sharing_the_same_store()
    {
        var store = new InMemoryGridViewStore();
        var rows = new[] { new Row(1, "الف", 7m) };
        RenderFragment columns = builder =>
        {
            builder.OpenComponent<PropertyColumn<Row, string>>(0);
            builder.AddAttribute(1, "Property", (Expression<Func<Row, string>>)(r => r.Name));
            builder.AddAttribute(2, "Title", "نام");
            builder.CloseComponent();
            builder.OpenComponent<PropertyColumn<Row, decimal>>(3);
            builder.AddAttribute(4, "Property", (Expression<Func<Row, decimal>>)(r => r.Qty));
            builder.AddAttribute(5, "Title", "مقدار");
            builder.CloseComponent();
        };
        await using var ctx = Context(store);
        var first = ctx.Render<ErpDataGrid<Row>>(p => p
            .Add(x => x.GridKey, "grid-a")
            .Add(x => x.Columns, columns)
            .Add(x => x.ServerData, (GridState<Row> state, CancellationToken _) =>
                Task.FromResult(new GridData<Row> { Items = rows, TotalItems = rows.Length })));
        var second = ctx.Render<ErpDataGrid<Row>>(p => p
            .Add(x => x.GridKey, "grid-b")
            .Add(x => x.Columns, columns)
            .Add(x => x.ServerData, (GridState<Row> state, CancellationToken _) =>
                Task.FromResult(new GridData<Row> { Items = rows, TotalItems = rows.Length })));
        first.WaitForAssertion(() => Assert.NotEmpty(first.FindAll("tbody tr")));
        second.WaitForAssertion(() => Assert.NotEmpty(second.FindAll("tbody tr")));

        first.Find("[data-grid-save-view]").Click();
        first.Find("[data-save-view-panel] input").Input("نمای الف");
        await first.InvokeAsync(() => first.Find("[data-view-save-confirm]").Click());
        var saved = (await store.GetAsync("grid-a")).Single();
        Assert.Empty(await store.GetAsync("grid-b"));

        second.Find("[data-grid-save-view]").Click();
        second.WaitForAssertion(() => Assert.NotNull(second.Find("[data-views-empty]")));
        Assert.DoesNotContain(second.FindAll("[data-grid-view]"), x => x.GetAttribute("data-grid-view") == "نمای الف");

        await store.DeleteAsync(saved.Id);
        Assert.Empty(await store.GetAsync("grid-a"));
    }

    [Fact]
    public async Task Saved_view_with_stable_keys_survives_persian_title_rename_and_keeps_hidden_and_order()
    {
        var store = new InMemoryGridViewStore();
        await store.SaveAsync("rename-grid", new ErpGridView("کلیدها", ["prop:Qty"], null, false, null, 0, "rename-grid", ["prop:Qty", "prop:Name"]));
        var rows = new[] { new Row(1, "الف", 7m) };
        RenderFragment columns = builder =>
        {
            builder.OpenComponent<PropertyColumn<Row, string>>(0);
            builder.AddAttribute(1, "Property", (Expression<Func<Row, string>>)(r => r.Name));
            builder.AddAttribute(2, "Title", "عنوان فارسی تازه");
            builder.CloseComponent();
            builder.OpenComponent<PropertyColumn<Row, decimal>>(3);
            builder.AddAttribute(4, "Property", (Expression<Func<Row, decimal>>)(r => r.Qty));
            builder.AddAttribute(5, "Title", "کمیت");
            builder.CloseComponent();
        };
        await using var ctx = Context(store);
        var cut = ctx.Render<ErpDataGrid<Row>>(p => p
            .Add(x => x.GridKey, "rename-grid")
            .Add(x => x.Columns, columns)
            .Add(x => x.ServerData, (GridState<Row> state, CancellationToken _) =>
                Task.FromResult(new GridData<Row> { Items = rows, TotalItems = rows.Length })));
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("tbody tr")));
        cut.Find("[data-grid-save-view]").Click();
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("[data-grid-view='کلیدها']")));
        await cut.InvokeAsync(() => cut.Find("[data-grid-view='کلیدها']").Click());
        cut.WaitForAssertion(() => Assert.True(cut.FindAll("[data-grid-columns]").Count == 1));
        cut.Find("[data-grid-columns]").Click();
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("[data-columns-panel]")));
        Assert.Equal(["کمیت", "عنوان فارسی تازه"], cut.FindAll("[data-column-item]").Select(x => x.GetAttribute("data-column-item") ?? "").ToArray());
        Assert.Null(cut.Find("[data-column-visible='کمیت']").GetAttribute("checked"));
        Assert.Equal(["عنوان فارسی تازه"], cut.FindAll("thead th").Select(x => x.TextContent.Trim()).Where(t => t.Length > 0).ToArray());
    }

    [Fact]
    public async Task Grid_columns_panel_omits_untitled_selection_column()
    {
        var store = new InMemoryGridViewStore();
        var rows = new[] { new Row(1, "الف", 1m) };
        await using var ctx = Context(store);
        var cut = ctx.Render<ErpDataGrid<Row>>(p => p
            .Add(x => x.GridKey, "selectable-grid")
            .Add(x => x.Selectable, true)
            .Add(x => x.Columns, (RenderFragment)(builder =>
            {
                builder.OpenComponent<PropertyColumn<Row, string>>(0);
                builder.AddAttribute(1, "Property", (Expression<Func<Row, string>>)(r => r.Name));
                builder.AddAttribute(2, "Title", "نام");
                builder.CloseComponent();
            }))
            .Add(x => x.ServerData, (GridState<Row> state, CancellationToken _) =>
                Task.FromResult(new GridData<Row> { Items = rows, TotalItems = rows.Length })));
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("tbody tr")));
        cut.Find("[data-grid-columns]").Click();
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("[data-columns-panel]")));
        var titles = cut.FindAll("[data-column-item]").Select(x => x.GetAttribute("data-column-item")).ToList();
        Assert.Equal(["نام"], titles);
        Assert.DoesNotContain(titles, t => Guid.TryParse(t, out _));
    }

    [Fact]
    public async Task Applying_saved_view_reorders_rendered_headers_and_cells()
    {
        var store = new InMemoryGridViewStore();
        await store.SaveAsync("ordered-grid", new ErpGridView("مرتب", [], null, false, null, 0, "ordered-grid", ["مقدار", "نام"]));
        var rows = new[] { new Row(1, "الف", 7m) };
        RenderFragment columns = builder =>
        {
            builder.OpenComponent<PropertyColumn<Row, string>>(0);
            builder.AddAttribute(1, "Property", (Expression<Func<Row, string>>)(r => r.Name));
            builder.AddAttribute(2, "Title", "نام");
            builder.CloseComponent();
            builder.OpenComponent<PropertyColumn<Row, decimal>>(3);
            builder.AddAttribute(4, "Property", (Expression<Func<Row, decimal>>)(r => r.Qty));
            builder.AddAttribute(5, "Title", "مقدار");
            builder.CloseComponent();
        };
        await using var ctx = Context(store);
        var cut = ctx.Render<ErpDataGrid<Row>>(p => p
            .Add(x => x.GridKey, "ordered-grid")
            .Add(x => x.Columns, columns)
            .Add(x => x.ServerData, (GridState<Row> state, CancellationToken _) =>
                Task.FromResult(new GridData<Row> { Items = rows, TotalItems = rows.Length })));
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("tbody tr")));
        static string[] Headers(BunitContext ctx, IRenderedComponent<ErpDataGrid<Row>> cut) =>
            [.. cut.FindAll("thead th").Select(x => x.TextContent.Trim()).Where(t => t.Length > 0)];
        static string[] Cells(IRenderedComponent<ErpDataGrid<Row>> cut) =>
            [.. cut.FindAll("tbody tr")[0].QuerySelectorAll("td").Select(x => x.TextContent.Trim()).Where(t => t.Length > 0)];
        Assert.Equal(["نام", "مقدار"], Headers(ctx, cut));
        Assert.Equal(["الف", "7"], Cells(cut));

        cut.Find("[data-grid-save-view]").Click();
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("[data-grid-view='مرتب']")));
        await cut.InvokeAsync(() => cut.Find("[data-grid-view='مرتب']").Click());
        cut.WaitForAssertion(() => Assert.Equal(["مقدار", "نام"], Headers(ctx, cut)));
        Assert.Equal(["7", "الف"], Cells(cut));

        // Full refresh: a brand-new grid instance backed by the same store still renders the saved order after apply.
        var refreshed = ctx.Render<ErpDataGrid<Row>>(p => p
            .Add(x => x.GridKey, "ordered-grid")
            .Add(x => x.Columns, columns)
            .Add(x => x.ServerData, (GridState<Row> state, CancellationToken _) =>
                Task.FromResult(new GridData<Row> { Items = rows, TotalItems = rows.Length })));
        refreshed.WaitForAssertion(() => Assert.NotEmpty(refreshed.FindAll("tbody tr")));
        refreshed.Find("[data-grid-save-view]").Click();
        refreshed.WaitForAssertion(() => Assert.NotEmpty(refreshed.FindAll("[data-grid-view='مرتب']")));
        await refreshed.InvokeAsync(() => refreshed.Find("[data-grid-view='مرتب']").Click());
        refreshed.WaitForAssertion(() => Assert.Equal(["مقدار", "نام"], Headers(ctx, refreshed)));
        Assert.Equal(["7", "الف"], Cells(refreshed));
    }

    [Fact]
    public async Task Grid_view_delete_removes_item_from_store()
    {
        var store = new InMemoryGridViewStore();
        await store.SaveAsync("g", new ErpGridView("قدیمی", [], null, false));
        var rows = new[] { new Row(1, "الف", 1m) };
        await using var ctx = Context(store);
        var cut = ctx.Render<ErpDataGrid<Row>>(p => p
            .Add(x => x.GridKey, "g")
            .Add(x => x.ServerData, (GridState<Row> state, CancellationToken _) =>
                Task.FromResult(new GridData<Row> { Items = rows, TotalItems = rows.Length })));
        cut.Find("[data-grid-save-view]").Click();
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("[data-grid-view='قدیمی']")));
        await cut.InvokeAsync(() => cut.Find("[data-grid-view-delete='قدیمی']").Click());
        cut.WaitForAssertion(() => Assert.Empty(store.GetAsync("g").GetAwaiter().GetResult()));
    }
}
