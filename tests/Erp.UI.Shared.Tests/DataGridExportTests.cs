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

    private static readonly IReadOnlyList<ErpExportColumn<Row>> ThreeExplicitColumns =
    [
        new("نام", r => PersianDigitsHelper(r.Name)),
        new("مقدار", r => r.Qty.ToString(System.Globalization.CultureInfo.InvariantCulture)),
        new("شناسه", r => r.Id.ToString(System.Globalization.CultureInfo.InvariantCulture))
    ];

    private static BunitContext Context(IErpGridViewStore store)
    {
        var ctx = Context();
        ctx.Services.AddSingleton(store);
        return ctx;
    }

    private static IRenderedComponent<ErpDataGrid<Row>> RenderExportGrid(BunitContext ctx, Row[] rows, string gridKey)
        => ctx.Render<ErpDataGrid<Row>>(p => p
            .Add(x => x.RowsPerPage, 20)
            .Add(x => x.GridKey, gridKey)
            .Add(x => x.ExportTitle, "خروجی نما")
            .Add(x => x.ExportColumns, ThreeExplicitColumns)
            .Add(x => x.Selectable, true)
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
                builder.OpenComponent<PropertyColumn<Row, int>>(6);
                builder.AddAttribute(7, "Property", (Expression<Func<Row, int>>)(r => r.Id));
                builder.AddAttribute(8, "Title", "شناسه");
                builder.CloseComponent();
                builder.OpenComponent<TemplateColumn<Row>>(9);
                builder.AddAttribute(10, "Title", "اقدامات");
                builder.AddAttribute(11, "Sortable", false);
                builder.AddAttribute(12, "CellTemplate", (RenderFragment<CellContext<Row>>)(_ => __builder =>
                {
                    __builder.AddContent(0, "حذف");
                }));
                builder.CloseComponent();
            }))
            .Add(x => x.ServerData, (GridState<Row> state, CancellationToken _) =>
                Task.FromResult(new GridData<Row> { Items = rows, TotalItems = rows.Length })));

    [Fact]
    public async Task Export_xlsx_follows_applied_view_hidden_columns_and_order_without_checkbox_or_actions()
    {
        var store = new InMemoryGridViewStore();
        await store.SaveAsync("export-view-grid", new ErpGridView("نمای خروجی", ["شناسه"], null, false, null, 0, "export-view-grid", ["مقدار", "نام", "شناسه", "اقدامات"]));
        var rows = new[] { new Row(11, "الف", 7m), new Row(12, "ب", 3m) };
        await using var ctx = Context(store);
        var cut = RenderExportGrid(ctx, rows, "export-view-grid");
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("tbody tr")));
        Assert.Equal(["نام", "مقدار", "شناسه"], cut.Instance.EffectiveExportColumns.Select(c => c.Title));
        cut.Find("[data-grid-save-view]").Click();
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("[data-grid-view='نمای خروجی']")));

        await cut.InvokeAsync(() => cut.Find("[data-grid-view='نمای خروجی']").Click());
        cut.WaitForAssertion(() => Assert.Equal(["مقدار", "نام", "اقدامات"], cut.FindAll("thead th").Select(t => t.TextContent.Trim()).Where(t => t.Length > 0).ToArray()));
        cut.WaitForAssertion(() => Assert.Equal(["مقدار", "نام"], cut.Instance.EffectiveExportColumns.Select(c => c.Title)));

        var file = await cut.InvokeAsync(() => cut.Instance.BuildExcelAsync());
        using var book = new XLWorkbook(new MemoryStream(file.Bytes));
        var sheet = book.Worksheets.First();
        Assert.Equal("مقدار", sheet.Cell(1, 1).GetString());
        Assert.Equal("نام", sheet.Cell(1, 2).GetString());
        Assert.Equal("7", sheet.Cell(2, 1).GetString());
        Assert.Equal("الف", sheet.Cell(2, 2).GetString());
        Assert.Equal(2, sheet.RangeUsed()!.ColumnCount());

        var headers = Enumerable.Range(1, sheet.RangeUsed()!.ColumnCount()).Select(c => sheet.Cell(1, c).GetString()).ToList();
        Assert.DoesNotContain("شناسه", headers);
        Assert.DoesNotContain("اقدامات", headers);
    }

    [Fact]
    public async Task Export_pdf_follows_applied_view_hidden_columns_and_order()
    {
        var store = new InMemoryGridViewStore();
        await store.SaveAsync("export-pdf-grid", new ErpGridView("نمای PDF", ["شناسه"], null, false, null, 0, "export-pdf-grid", ["مقدار", "نام", "شناسه", "اقدامات"]));
        var rows = new[] { new Row(11, "الف", 7m) };
        await using var ctx = Context(store);
        var cut = RenderExportGrid(ctx, rows, "export-pdf-grid");
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("tbody tr")));
        cut.Find("[data-grid-save-view]").Click();
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("[data-grid-view='نمای PDF']")));
        await cut.InvokeAsync(() => cut.Find("[data-grid-view='نمای PDF']").Click());
        cut.WaitForAssertion(() => Assert.Equal(["مقدار", "نام"], cut.Instance.EffectiveExportColumns.Select(c => c.Title)));

        var file = await cut.InvokeAsync(() => cut.Instance.BuildPdfAsync());
        Assert.Equal("%PDF-", System.Text.Encoding.ASCII.GetString(file.Bytes, 0, 5));

        var pdftotext = new[] { "/usr/bin/pdftotext", "/usr/local/bin/pdftotext" }.FirstOrDefault(File.Exists);
        if (pdftotext is null) return; // ابزار استخراج متن در این محیط نیست؛ ادعای تست PDF واقعی نمی‌شود.

        var path = Path.Combine(Path.GetTempPath(), $"erp-export-{Guid.NewGuid():N}.pdf");
        await File.WriteAllBytesAsync(path, file.Bytes);
        try
        {
            using var probe = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(pdftotext, $"-layout \"{path}\" -")
            {
                RedirectStandardOutput = true,
                UseShellExecute = false
            })!;
            var text = await probe.StandardOutput.ReadToEndAsync();
            await probe.WaitForExitAsync();
            Assert.Equal(0, probe.ExitCode);
            var clean = System.Text.RegularExpressions.Regex.Replace(text, "[\\u200e\\u200f\\u202a-\\u202e\\u2066-\\u2069\\u0640]", "");
            Assert.Contains("مقدار", clean);
            Assert.Contains("نام", clean);
            Assert.Contains("الف", clean);
            Assert.DoesNotContain("شناسه", clean);
            Assert.DoesNotContain("اقدامات", clean);
            Assert.DoesNotContain("حذف", clean);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
