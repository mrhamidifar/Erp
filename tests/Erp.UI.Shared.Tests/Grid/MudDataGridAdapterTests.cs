using Bunit;
using Erp.UI.Shared.Components;
using Erp.UI.Shared.Components.Grid;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;

namespace Erp.UI.Shared.Tests;

public sealed class MudDataGridAdapterTests
{
    public sealed record Row(int Id, string Name, decimal Qty);

    [Fact]
    public async Task Adapter_exposes_rendered_columns_metadata_hidden_order_and_paging_without_other_reflection()
    {
        await using var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddMudServices();
        var rows = new[] { new Row(1, "الف", 7m) };
        RenderFragment columnDefs = builder =>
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
        var cut = ctx.Render<ErpDataGrid<Row>>(p => p
            .Add(x => x.GridKey, "adapter-grid")
            .Add(x => x.Columns, columnDefs)
            .Add(x => x.ServerData, (GridState<Row> state, CancellationToken _) =>
                Task.FromResult(new GridData<Row> { Items = rows, TotalItems = 50 })));
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("tbody tr")));

        var mud = cut.FindComponent<MudBlazor.MudDataGrid<Row>>().Instance;
        var columns = MudDataGridAdapter.RenderedColumns(mud);
        Assert.Equal(2, columns.Count);
        Assert.Equal(["Name", "Qty"], columns.Select(MudDataGridAdapter.PropertyName));
        Assert.Equal(["نام", "مقدار"], columns.Select(MudDataGridAdapter.ColumnTitle));
        Assert.NotNull(MudDataGridAdapter.SortBy(columns[0]));
        Assert.False(MudDataGridAdapter.IsHidden(columns[0]));

        await cut.InvokeAsync(() => MudDataGridAdapter.SetColumnHiddenAsync(columns[0], true));
        cut.Render();
        cut.WaitForAssertion(() => Assert.DoesNotContain(cut.FindAll("thead th"), th => th.TextContent.Contains("نام")));

        var qtyColumn = MudDataGridAdapter.RenderedColumns(mud).Single(c => MudDataGridAdapter.PropertyName(c) == "Qty");
        await cut.InvokeAsync(() => MudDataGridAdapter.SetColumnOrderAsync(qtyColumn, 0));
        Assert.Equal(0, MudDataGridAdapter.ColumnOrder(qtyColumn));

        await cut.InvokeAsync(() => MudDataGridAdapter.SetCurrentPage(mud, 1));
        Assert.Equal(1, mud.CurrentPage);
    }
}
