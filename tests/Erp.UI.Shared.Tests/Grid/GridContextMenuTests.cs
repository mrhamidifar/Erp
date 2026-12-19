using Bunit;
using Erp.UI.Shared.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;

namespace Erp.UI.Shared.Tests;

public sealed class GridContextMenuTests
{
    public sealed record Row(int Id, string Name);

    private sealed class Harness
    {
        public List<string> Calls = [];
        public BunitContext Ctx = null!;
        public IRenderedComponent<ErpDataGrid<Row>> Cut = null!;
    }

    private static async Task<Harness> RenderAsync(bool deleteCb = true)
    {
        var h = new Harness();
        h.Ctx = new BunitContext();
        h.Ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        h.Ctx.Services.AddMudServices();
        var rows = new[] { new Row(1, "A"), new Row(2, "B") };
        h.Cut = h.Ctx.Render<ErpDataGrid<Row>>(p => p
            .Add(x => x.ServerData, (GridState<Row> s, CancellationToken _) =>
                Task.FromResult(new GridData<Row> { Items = rows, TotalItems = rows.Length }))
            .Add(x => x.RowClicked, row => { h.Calls.Add("details:" + row.Id); return Task.CompletedTask; })
            .Add(x => x.EditRequested, row => { h.Calls.Add("edit:" + row.Id); return Task.CompletedTask; })
            .Add(x => x.CopyRequested, row => { h.Calls.Add("copy:" + row.Id); return Task.CompletedTask; })
            .Add(x => x.DeleteRequested, deleteCb ? (Func<Row, Task>)(row => { h.Calls.Add("delete:" + row.Id); return Task.CompletedTask; }) : null));
        h.Cut.WaitForAssertion(() => Assert.Equal(2, h.Cut.FindAll("tbody tr").Count));
        return h;
    }

    [Fact]
    public async Task Context_menu_opens_for_row_with_actions_and_positions()
    {
        var h = await RenderAsync();
        await h.Cut.InvokeAsync(() => h.Cut.Instance.OnContextRow(1, 120, 140));
        var menu = h.Cut.Find("[data-context-menu]");
        Assert.Contains("left:120px", menu.GetAttribute("style"));
        Assert.Equal(4, menu.QuerySelectorAll("button").Length);
        await h.Cut.InvokeAsync(() => menu.QuerySelector("[data-ctx=edit]")!.Click());
        Assert.Equal("edit:2", h.Calls.Single());
        Assert.Empty(h.Cut.FindAll("[data-context-menu]"));
    }

    [Fact]
    public async Task Context_menu_exports_single_row_as_excel()
    {
        var h = new Harness();
        h.Ctx = new BunitContext();
        h.Ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        h.Ctx.Services.AddMudServices();
        var rows = new[] { new Row(1, "A") };
        var cut = h.Ctx.Render<ErpDataGrid<Row>>(p => p
            .Add(x => x.ExportTitle, "تک ردیف")
            .Add(x => x.ExportColumns, new[] { new Erp.UI.Shared.Export.ErpExportColumn<Row>("نام", r => r.Name) })
            .Add(x => x.ServerData, (GridState<Row> s, CancellationToken _) =>
                Task.FromResult(new GridData<Row> { Items = rows, TotalItems = rows.Length })));
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll("tbody tr")));
        await cut.InvokeAsync(() => cut.Instance.OnContextRow(0, 10, 20));
        Assert.NotNull(cut.Find("[data-ctx=export-row]"));
        await cut.InvokeAsync(() => cut.Find("[data-ctx=export-row]").Click());
        var call = Assert.Single(h.Ctx.JSInterop.Invocations, i => i.Identifier == "downloadFile");
        var base64 = call.Arguments[2] as string;
        Assert.NotNull(base64);
        using var wb = new ClosedXML.Excel.XLWorkbook(new MemoryStream(Convert.FromBase64String(base64!)));
        var sheet = wb.Worksheet(1);
        Assert.Equal(2, sheet.LastRowUsed()!.RowNumber());
        Assert.Equal("A", sheet.Cell(2, 1).GetString());
    }

    [Fact]
    public async Task Context_menu_toggles_pin_and_reports_pinned_state()
    {
        var h = await RenderAsync();
        var pinned = false;
        var calls = 0;
        // Re-render with pin callback and state provider.
        await h.Ctx.DisposeAsync();
        await using var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddMudServices();
        var rows = new[] { new Row(1, "A") };
        var cut = ctx.Render<ErpDataGrid<Row>>(p => p
            .Add(x => x.IsPinned, _ => pinned)
            .Add(x => x.TogglePinRequested, row => { calls++; pinned = !pinned; return Task.CompletedTask; })
            .Add(x => x.ServerData, (GridState<Row> s, CancellationToken _) =>
                Task.FromResult(new GridData<Row> { Items = rows, TotalItems = rows.Length })));
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll("tbody tr")));
        await cut.InvokeAsync(() => cut.Instance.OnContextRow(0, 10, 20));
        Assert.Contains("پین کردن", cut.Find("[data-ctx=pin]").TextContent);
        await cut.InvokeAsync(() => cut.Find("[data-ctx=pin]").Click());
        Assert.Equal(1, calls);
        await cut.InvokeAsync(() => cut.Instance.OnContextRow(0, 10, 20));
        Assert.Contains("حذف پین", cut.Find("[data-ctx=pin]").TextContent);
    }

    [Fact]
    public async Task Context_menu_delete_copy_details_and_backdrop_close()
    {
        var h = await RenderAsync();
        await h.Cut.InvokeAsync(() => h.Cut.Instance.OnContextRow(0, 10, 20));
        await h.Cut.InvokeAsync(() => h.Cut.Find("[data-ctx=details]").Click());
        await h.Cut.InvokeAsync(() => h.Cut.Instance.OnContextRow(0, 10, 20));
        await h.Cut.InvokeAsync(() => h.Cut.Find("[data-ctx=copy]").Click());
        await h.Cut.InvokeAsync(() => h.Cut.Instance.OnContextRow(0, 10, 20));
        await h.Cut.InvokeAsync(() => h.Cut.Find("[data-ctx=delete]").Click());
        Assert.Equal(new[] { "details:1", "copy:1", "delete:1" }, h.Calls);
        await h.Cut.InvokeAsync(() => h.Cut.Instance.OnContextRow(0, 10, 20));
        await h.Cut.InvokeAsync(() => h.Cut.Find(".erp-grid-context-backdrop").Click());
        Assert.Empty(h.Cut.FindAll("[data-context-menu]"));
    }
}
