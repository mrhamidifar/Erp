using Bunit;
using Erp.UI.Shared.Components;
using Erp.UI.Shared.Export;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;

namespace Erp.UI.Shared.Tests;

public sealed class FormExportTests
{
    private static BunitContext Context()
    {
        var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddMudServices();
        return ctx;
    }

    [Fact]
    public void Form_pdf_document_produces_pdf_bytes()
    {
        var document = new ErpFormPdfDocument("سفارش مشتری", "شماره سفارش: ۱۲۳",
            [new("مشتری", "شرکت آزمون"), new("تاریخ سفارش", "۱۴۰۵/۰۹/۲۴")],
            [new("اقلام سفارش", ["ردیف", "کالا", "مقدار"], [["۱", "فیلم PVC", "۱۲٫۵"]], [new("جمع مقدار", "۱۲٫۵")])]);
        var bytes = ErpFormPdf.Write(document);
        Assert.True(bytes.Length > 1000);
        Assert.Equal("%PDF-", System.Text.Encoding.ASCII.GetString(bytes, 0, 5));
    }

    [Fact]
    public async Task Window_content_shows_print_and_pdf_buttons()
    {
        await using var ctx = Context();
        var cut = ctx.Render<ErpWindowContent>(p => p
            .Add(x => x.Title, "فرم نمونه")
            .Add(x => x.PdfDocument, new ErpFormPdfDocument("فرم نمونه", null, [new("عنوان", "مقدار")]))
            .Add(x => x.ChildContent, (Microsoft.AspNetCore.Components.RenderFragment)(b => b.AddMarkupContent(0, "<p>محتوا</p>"))));
        Assert.NotNull(cut.Find("[data-window-print]"));
        Assert.NotNull(cut.Find("[data-window-pdf]"));

        var file = await cut.Instance.BuildPdfFileAsync();
        Assert.NotNull(file);
        Assert.EndsWith(".pdf", file!.FileName);
        Assert.Equal("%PDF-", System.Text.Encoding.ASCII.GetString(file.Bytes, 0, 5));

        await cut.InvokeAsync(() => cut.Instance.PrintAsync());
        await cut.InvokeAsync(() => cut.Instance.ExportPdfAsync());
    }

    [Fact]
    public async Task Crud_page_exposes_export_actions_and_hides_them_when_disabled()
    {
        await using var ctx = Context();
        var shown = ctx.Render<ErpCrudPage>(p => p.Add(x => x.Title, "فرم").Add(x => x.ChildContent, (Microsoft.AspNetCore.Components.RenderFragment)(b => b.AddMarkupContent(0, "<p>محتوا</p>"))));
        Assert.NotNull(shown.Find("[data-window-print]"));
        Assert.NotNull(shown.Find("[data-window-pdf]"));

        var hidden = ctx.Render<ErpCrudPage>(p => p.Add(x => x.Title, "فرم").Add(x => x.ShowExport, false));
        Assert.Empty(hidden.FindAll("[data-window-print]"));
        Assert.Empty(hidden.FindAll("[data-window-pdf]"));
    }

    [Fact]
    public async Task Window_pdf_button_falls_back_to_print_without_document_model()
    {
        await using var ctx = Context();
        var cut = ctx.Render<ErpWindowContent>(p => p.Add(x => x.Title, "فرم بدون سند"));
        Assert.Null(await cut.Instance.BuildPdfFileAsync());
        await cut.InvokeAsync(() => cut.Instance.ExportPdfAsync());
    }

    [Fact]
    public async Task Crud_page_busy_shows_loading_overlay()
    {
        await using var ctx = Context();
        var busy = ctx.Render<ErpCrudPage>(p => p.Add(x => x.Title, "فرم").Add(x => x.Busy, true));
        Assert.NotNull(busy.Find("[data-busy-overlay]"));
        Assert.Contains("در حال بارگذاری…", busy.Find("[data-busy-overlay]").TextContent);
        var idle = ctx.Render<ErpCrudPage>(p => p.Add(x => x.Title, "فرم"));
        Assert.Empty(idle.FindAll("[data-busy-overlay]"));
    }
}
