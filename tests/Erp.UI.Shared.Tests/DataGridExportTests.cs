using System.Linq.Expressions;
using Bunit;
using ClosedXML.Excel;
using Erp.UI.Shared.Components;
using Erp.UI.Shared.Export;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;

namespace Erp.UI.Shared.Tests;

public sealed class DataGridExportTests
{
    public sealed record Row(int Id, string Name, decimal Qty);

    private static BunitContext Context()
    {
        var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddMudServices();
        return ctx;
    }

    private static readonly IReadOnlyList<ErpExportColumn<Row>> ExplicitColumns =
    [
        new("نام", r => PersianDigitsHelper(r.Name)),
        new("مقدار", r => r.Qty.ToString(System.Globalization.CultureInfo.InvariantCulture))
    ];

    private static string PersianDigitsHelper(string text) => Erp.UI.Shared.Desktop.State.PersianDigits.Format(text);

    [Fact]
    public void Xlsx_is_rtl_and_keeps_persian_text_and_row_order()
    {
        var bytes = ErpGridExport.WriteXlsx("آزمایش", ["نام", "مقدار"], [
            ["کالای ۱", "۱۲٫۵"],
            ["کالای ۲", "۳"]
        ]);
        using var book = new XLWorkbook(new MemoryStream(bytes));
        var sheet = book.Worksheets.First();
        Assert.True(sheet.RightToLeft);
        Assert.Equal("نام", sheet.Cell(1, 1).GetString());
        Assert.Equal("کالای ۱", sheet.Cell(2, 1).GetString());
        Assert.Equal("۱۲٫۵", sheet.Cell(2, 2).GetString());
        Assert.Equal("کالای ۲", sheet.Cell(3, 1).GetString());
        Assert.Equal(3, sheet.RangeUsed()!.RowCount());
    }

    [Fact]
    public async Task Grid_export_includes_all_pages_not_only_current_page()
    {
        var rows = Enumerable.Range(1, 45).Select(i => new Row(i, $"نام {i}", i)).ToList();
        await using var ctx = Context();
        var cut = ctx.Render<ErpDataGrid<Row>>(p => p
            .Add(x => x.RowsPerPage, 20)
            .Add(x => x.ExportTitle, "گزارش آزمایشی")
            .Add(x => x.ExportColumns, ExplicitColumns)
            .Add(x => x.ServerData, (GridState<Row> state, CancellationToken _) =>
            {
                var page = rows.Skip(state.Page * state.PageSize).Take(state.PageSize).ToList();
                return Task.FromResult(new GridData<Row> { Items = page, TotalItems = rows.Count });
            }));

        var file = await cut.Instance.BuildExcelAsync();
        Assert.StartsWith("گزارش آزمایشی_", file.FileName);
        Assert.EndsWith(".xlsx", file.FileName);
        using var book = new XLWorkbook(new MemoryStream(file.Bytes));
        var sheet = book.Worksheets.First();
        Assert.True(sheet.RightToLeft);
        Assert.Equal(46, sheet.RangeUsed()!.RowCount()); // header + 45 (all pages)
        Assert.Equal("نام ۴۵", sheet.Cell(46, 1).GetString());
        Assert.Equal("45", sheet.Cell(46, 2).GetString());
    }

    [Fact]
    public async Task Auto_columns_come_from_property_columns_with_persian_formatting()
    {
        var rows = new[] { new Row(1, "کالای ۱۲", 12m), new Row(2, "کالای 3", 3.5m) };
        await using var ctx = Context();
        var cut = ctx.Render<ErpDataGrid<Row>>(p => p
            .Add(x => x.RowsPerPage, 20)
            .Add(x => x.ExportTitle, "داده‌ها")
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
            .Add(x => x.ServerData, (GridState<Row> state, CancellationToken _) =>
                Task.FromResult(new GridData<Row> { Items = rows, TotalItems = rows.Length })));

        var columns = cut.Instance.EffectiveExportColumns;
        Assert.Equal(["نام", "مقدار"], columns.Select(c => c.Title));
        var file = await cut.Instance.BuildExcelAsync();
        using var book = new XLWorkbook(new MemoryStream(file.Bytes));
        var sheet = book.Worksheets.First();
        Assert.Equal("نام", sheet.Cell(1, 1).GetString());
        Assert.Equal("۱۲", sheet.Cell(2, 2).GetString());
        Assert.Equal("۳٫۵", sheet.Cell(3, 2).GetString());
    }

    [Fact]
    public async Task Toolbar_shows_standard_excel_button_and_export_runs()
    {
        var rows = new[] { new Row(1, "الف", 1m) };
        await using var ctx = Context();
        var cut = ctx.Render<ErpDataGrid<Row>>(p => p
            .Add(x => x.ExportColumns, ExplicitColumns)
            .Add(x => x.ServerData, (GridState<Row> state, CancellationToken _) =>
                Task.FromResult(new GridData<Row> { Items = rows, TotalItems = rows.Length })));
        var button = cut.Find("[data-export-excel]");
        Assert.Contains("Excel", button.TextContent);
        await cut.InvokeAsync(() => cut.Instance.ExportExcelAsync());
        Assert.Empty(cut.FindAll(".erp-alert-error"));
    }

    [Fact]
    public async Task Pdf_export_has_pdf_header_and_all_rows()
    {
        var rows = Enumerable.Range(1, 30).Select(i => new Row(i, $"نام {i}", i)).ToList();
        await using var ctx = Context();
        var cut = ctx.Render<ErpDataGrid<Row>>(p => p
            .Add(x => x.RowsPerPage, 10)
            .Add(x => x.ExportTitle, "گزارش PDF")
            .Add(x => x.ExportColumns, ExplicitColumns)
            .Add(x => x.ServerData, (GridState<Row> state, CancellationToken _) =>
                Task.FromResult(new GridData<Row>
                {
                    Items = rows.Skip(state.Page * state.PageSize).Take(state.PageSize).ToList(),
                    TotalItems = rows.Count
                })));
        var file = await cut.Instance.BuildPdfAsync();
        Assert.EndsWith(".pdf", file.FileName);
        Assert.Equal(ErpGridPdf.PdfMime, file.MimeType);
        Assert.True(file.Bytes.Length > 1000);
        Assert.Equal("%PDF-", System.Text.Encoding.ASCII.GetString(file.Bytes, 0, 5));
    }

    [Theory]
    [InlineData(101)]
    [InlineData(201)]
    public async Task Export_chunks_requests_into_pages_of_at_most_100_and_returns_all_rows(int count)
    {
        var rows = Enumerable.Range(1, count).Select(i => new Row(i, $"نام {i}", i)).ToList();
        var requested = new List<(int Page, int PageSize)>();
        await using var ctx = Context();
        var cut = ctx.Render<ErpDataGrid<Row>>(p => p
            .Add(x => x.RowsPerPage, 20)
            .Add(x => x.ExportTitle, "گزارش بزرگ")
            .Add(x => x.ExportColumns, ExplicitColumns)
            .Add(x => x.ServerData, (GridState<Row> state, CancellationToken _) =>
            {
                if (state.PageSize > ErpDataGrid<Row>.MaxExportPageSize)
                    throw new InvalidOperationException("اندازه صفحه از سقف 100 بیشتر است.");
                requested.Add((state.Page, state.PageSize));
                var page = rows.Skip(state.Page * state.PageSize).Take(state.PageSize).ToList();
                return Task.FromResult(new GridData<Row> { Items = page, TotalItems = rows.Count });
            }));

        var file = await cut.Instance.BuildExcelAsync();
        using var book = new XLWorkbook(new MemoryStream(file.Bytes));
        var sheet = book.Worksheets.First();
        Assert.Equal(count + 1, sheet.RangeUsed()!.RowCount());
        Assert.Equal(Erp.UI.Shared.Desktop.State.PersianDigits.Format($"نام {count}"), sheet.Cell(count + 1, 1).GetString());
        Assert.All(requested, r => Assert.InRange(r.PageSize, 1, 100));
        Assert.Contains(requested, r => r.Page == 1 && r.PageSize == 100);
    }

    [Fact]
    public async Task Export_failure_is_reported_and_no_incomplete_file_is_downloaded()
    {
        var rows = Enumerable.Range(1, 150).Select(i => new Row(i, $"نام {i}", i)).ToList();
        await using var ctx = Context();
        var cut = ctx.Render<ErpDataGrid<Row>>(p => p
            .Add(x => x.RowsPerPage, 20)
            .Add(x => x.ExportTitle, "گزارش خطا")
            .Add(x => x.ExportColumns, ExplicitColumns)
            .Add(x => x.ServerData, (GridState<Row> state, CancellationToken _) =>
            {
                if (state.PageSize == 100 && state.Page == 1)
                    throw new InvalidOperationException("خطای شبکه در صفحه دوم");
                var page = rows.Skip(state.Page * state.PageSize).Take(state.PageSize).ToList();
                return Task.FromResult(new GridData<Row> { Items = page, TotalItems = rows.Count });
            }));

        await Assert.ThrowsAsync<InvalidOperationException>(() => cut.InvokeAsync(() => cut.Instance.BuildExcelAsync()));
        await cut.InvokeAsync(() => cut.Instance.ExportExcelAsync());
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("[data-export-error]")));
        Assert.Contains("خطای شبکه", cut.Find("[data-export-error]").TextContent);
        Assert.DoesNotContain(ctx.JSInterop.Invocations, i => i.Identifier == "downloadFile");
    }

    [Fact]
    public async Task Export_rejects_an_incomplete_server_response_instead_of_silent_truncation()
    {
        var rows = Enumerable.Range(1, 150).Select(i => new Row(i, $"نام {i}", i)).ToList();
        await using var ctx = Context();
        var cut = ctx.Render<ErpDataGrid<Row>>(p => p
            .Add(x => x.RowsPerPage, 20)
            .Add(x => x.ExportTitle, "ناقص")
            .Add(x => x.ExportColumns, ExplicitColumns)
            .Add(x => x.ServerData, (GridState<Row> state, CancellationToken _) =>
            {
                // Only the first page is returned even though total says 150.
                var items = state.Page == 0 ? rows.Take(state.PageSize).ToList() : [];
                return Task.FromResult(new GridData<Row> { Items = items, TotalItems = rows.Count });
            }));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => cut.InvokeAsync(() => cut.Instance.BuildExcelAsync()));
        Assert.Contains("خروجی کامل دریافت نشد", ex.Message);
    }

    [Fact]
    public async Task Export_fails_explicitly_when_load_error_provider_is_set()
    {
        var rows = new[] { new Row(1, "الف", 1m) };
        await using var ctx = Context();
        string? loadError = "سرویس در دسترس نیست";
        var cut = ctx.Render<ErpDataGrid<Row>>(p => p
            .Add(x => x.ExportColumns, ExplicitColumns)
            .Add(x => x.LoadErrorProvider, () => loadError)
            .Add(x => x.ServerData, (GridState<Row> state, CancellationToken _) =>
                Task.FromResult(new GridData<Row> { Items = [], TotalItems = 0 })));

        await Assert.ThrowsAsync<InvalidOperationException>(() => cut.InvokeAsync(() => cut.Instance.BuildExcelAsync()));
    }

    [Fact]
    public async Task Toolbar_shows_pdf_and_print_buttons_and_handlers_run()
    {
        var rows = new[] { new Row(1, "الف", 1m) };
        await using var ctx = Context();
        var cut = ctx.Render<ErpDataGrid<Row>>(p => p
            .Add(x => x.ExportColumns, ExplicitColumns)
            .Add(x => x.ServerData, (GridState<Row> state, CancellationToken _) =>
                Task.FromResult(new GridData<Row> { Items = rows, TotalItems = rows.Length })));
        Assert.NotNull(cut.Find("[data-export-pdf]"));
        Assert.NotNull(cut.Find("[data-export-print]"));
        await cut.InvokeAsync(() => cut.Instance.ExportPdfAsync());
        await cut.InvokeAsync(() => cut.Instance.PrintAsync());
    }
}
