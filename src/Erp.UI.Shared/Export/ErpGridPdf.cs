using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Erp.UI.Shared.Export;

/// <summary>
/// تولید PDF جدولی با QuestPDF و فونت Vazirmatn (ثبت‌شده از منابع توکار) — چیدمان RTL، متن‌ها همان مقادیر نمایشی هستند (ارقام فارسی/تاریخ شمسی از ستون‌های خروجی).
/// </summary>
public static class ErpGridPdf
{
    public const string PdfMime = "application/pdf";
    private static readonly object Gate = new();
    private static bool ready;

    /// <summary>ثبت لایسنس Community و فونت‌های Vazirmatn (یک‌بار در طول عمر فرایند).</summary>
    public static void EnsureFonts()
    {
        if (ready) return;
        lock (Gate)
        {
            if (ready) return;
            QuestPDF.Settings.License = LicenseType.Community;
            var assembly = typeof(ErpGridPdf).Assembly;
            foreach (var name in new[] { "Erp.UI.Shared.Fonts.Vazirmatn-Regular.ttf", "Erp.UI.Shared.Fonts.Vazirmatn-Bold.ttf" })
            {
                using var stream = assembly.GetManifestResourceStream(name);
                if (stream is not null) FontManager.RegisterFontFromStream(stream);
            }
            ready = true;
        }
    }

    public static byte[] Write(string title, IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<string?>> rows, string? caption = null)
    {
        EnsureFonts();
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(24);
                page.ContentFromRightToLeft();
                page.DefaultTextStyle(style => style.FontFamily("Vazirmatn").FontSize(9).FontColor("#1F2937"));

                page.Header().Column(header =>
                {
                    header.Item().PaddingBottom(4).Text(title).FontSize(15).Bold();
                    if (!string.IsNullOrWhiteSpace(caption)) header.Item().Text(caption).FontSize(9).FontColor("#5B6775");
                });

                page.Content().PaddingTop(10).Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        for (var i = 0; i < headers.Count; i++) columns.RelativeColumn();
                    });
                    table.Header(header =>
                    {
                        foreach (var text in headers)
                        {
                            header.Cell().Background("#EAF2FB").BorderBottom(0.75f).BorderColor("#9DB4CC")
                                .PaddingVertical(5).PaddingHorizontal(4).Text(text).Bold();
                        }
                    });
                    var striped = false;
                    foreach (var row in rows)
                    {
                        for (var i = 0; i < headers.Count; i++)
                        {
                            var value = i < row.Count ? row[i] ?? "" : "";
                            var cell = table.Cell();
                            IContainer container = striped ? cell.Background("#F7F9FC") : cell;
                            container.BorderBottom(0.5f).BorderColor("#D6DEE8").PaddingVertical(4).PaddingHorizontal(4).Text(value);
                        }
                        striped = !striped;
                    }
                });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("صفحه ");
                    text.CurrentPageNumber();
                    text.Span(" از ");
                    text.TotalPages();
                });
            });
        });
        return document.GeneratePdf();
    }
}
