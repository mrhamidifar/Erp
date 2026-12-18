using Bunit;
using Erp.UI.Shared.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;

namespace Erp.UI.Shared.Tests;

public sealed class GridViewTests
{
    public sealed record Row(int Id, string Name);

    private static BunitContext Context(IErpGridViewStore store)
    {
        var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddMudServices();
        ctx.Services.AddSingleton(store);
        return ctx;
    }

    [Fact]
    public void Store_is_per_user_and_per_grid()
    {
        var store = new InMemoryGridViewStore();
        store.Save("u1", "orders", new ErpGridView("نمای من", ["Name"], "OrderNumber", true));
        Assert.Single(store.Get("u1", "orders"));
        Assert.Empty(store.Get("u2", "orders"));
        Assert.Empty(store.Get("u1", "users"));
        store.Save("u1", "orders", new ErpGridView("نمای من", [], "Id", false));
        Assert.Equal("Id", store.Get("u1", "orders")[0].SortProperty);
    }

    [Fact]
    public async Task Grid_saves_current_view_and_shows_view_button()
    {
        var store = new InMemoryGridViewStore();
        var rows = new[] { new Row(1, "الف") };
        await using var ctx = Context(store);
        var cut = ctx.Render<ErpDataGrid<Row>>(p => p
            .Add(x => x.GridKey, "demo-grid")
            .Add(x => x.ServerData, (GridState<Row> state, CancellationToken _) =>
                Task.FromResult(new GridData<Row> { Items = rows, TotalItems = rows.Length })));
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("tbody tr")));
        cut.Find("[data-grid-save-view]").Click();
        Assert.Single(store.Get("", "demo-grid"));
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("[data-grid-view]")));
        await cut.InvokeAsync(() => cut.Find("[data-grid-view]").Click());
    }
}
