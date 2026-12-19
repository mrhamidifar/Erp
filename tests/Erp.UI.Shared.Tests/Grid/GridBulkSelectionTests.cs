using Bunit;
using Erp.UI.Shared.Components;
using Erp.UI.Shared.Export;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;

namespace Erp.UI.Shared.Tests;

public sealed class GridBulkSelectionTests
{
    public sealed record Row(int Id, string Name);

    [Fact]
    public async Task Selection_checkboxes_and_bulk_actions_work()
    {
        await using var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddMudServices();
        var rows = new[] { new Row(1, "الف"), new Row(2, "ب"), new Row(3, "ج") };
        IReadOnlyList<Row>? deleted = null, statused = null;
        var cut = ctx.Render<ErpDataGrid<Row>>(p => p
            .Add(x => x.Selectable, true)
            .Add(x => x.ExportTitle, "نمونه")
            .Add(x => x.ExportColumns, new[] { new ErpExportColumn<Row>("نام", r => r.Name) })
            .Add(x => x.ServerData, (GridState<Row> s, CancellationToken _) =>
                Task.FromResult(new GridData<Row> { Items = rows, TotalItems = rows.Length }))
            .Add(x => x.BulkDeleteRequested, list => { deleted = list; return Task.CompletedTask; })
            .Add(x => x.BulkStatusRequested, list => { statused = list; return Task.CompletedTask; }));
        cut.WaitForAssertion(() => Assert.Equal(3, cut.FindAll("[data-select]").Count));
        Assert.Single(cut.FindAll("[data-select-all]"));
        Assert.Empty(cut.FindAll("[data-bulk-delete]"));

        await cut.InvokeAsync(() => cut.FindAll("[data-select]")[0].Change(true));
        await cut.InvokeAsync(() => cut.FindAll("[data-select]")[1].Change(true));
        cut.WaitForAssertion(() => Assert.Equal("۲ انتخاب‌شده", cut.Find("[data-selection-count]").TextContent.Trim()));

        await cut.InvokeAsync(() => cut.Find("[data-bulk-delete]").Click());
        Assert.Equal(new[] { 1, 2 }, deleted!.Select(r => r.Id).ToArray());
        await cut.InvokeAsync(() => cut.Find("[data-bulk-status]").Click());
        Assert.Equal(new[] { 1, 2 }, statused!.Select(r => r.Id).ToArray());

        await cut.InvokeAsync(() => cut.Find("[data-select-all]").Change(true));
        cut.WaitForAssertion(() => Assert.Equal("۳ انتخاب‌شده", cut.Find("[data-selection-count]").TextContent.Trim()));
        await cut.InvokeAsync(() => cut.Find("[data-select-all]").Change(false));
        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll("[data-bulk-delete]")));
    }

    [Fact]
    public async Task Bulk_excel_downloads_selected_rows_only()
    {
        await using var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddMudServices();
        var rows = new[] { new Row(1, "الف"), new Row(2, "ب") };
        var cut = ctx.Render<ErpDataGrid<Row>>(p => p
            .Add(x => x.Selectable, true)
            .Add(x => x.ExportTitle, "نمونه")
            .Add(x => x.ExportColumns, new[] { new ErpExportColumn<Row>("نام", r => r.Name) })
            .Add(x => x.ServerData, (GridState<Row> s, CancellationToken _) =>
                Task.FromResult(new GridData<Row> { Items = rows, TotalItems = rows.Length })));
        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll("[data-select]").Count));
        await cut.InvokeAsync(() => cut.FindAll("[data-select]")[1].Change(true));
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("[data-bulk-excel]")));
        await cut.InvokeAsync(() => cut.Find("[data-bulk-excel]").Click());
        var calls = ctx.JSInterop.Invocations.Where(i => i.Identifier == "downloadFile").ToList();
        Assert.Single(calls);
        var base64 = calls[0].Arguments[2] as string;
        Assert.NotNull(base64);
        var bytes = Convert.FromBase64String(base64!);
        using var ms = new MemoryStream(bytes);
        using var wb = new ClosedXML.Excel.XLWorkbook(ms);
        var sheet = wb.Worksheet(1);
        Assert.Equal("ب", sheet.Cell(2, 1).GetString());
        Assert.Equal(2, sheet.LastRowUsed()!.RowNumber());
    }
}
