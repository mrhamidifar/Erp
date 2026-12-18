using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Erp.UI.Shared.Export;

public sealed record ErpFormPdfField(string Label, string? Value);

public sealed record ErpFormPdfTable(string Title, IReadOnlyList<string> Headers, IReadOnlyList<IReadOnlyList<string?>> Rows, IReadOnlyList<ErpFormPdfField>? Summary = null);

/// <summary>مدل «سند رسمی» فرم‌ها برای خروجی PDF: عنوان/زیرعنوان + فیلدهای کلید-مقدار + جدول‌ها + جمع‌بندی.</summary>
public sealed record ErpFormPdfDocument(string Title, string? Subtitle, IReadOnlyList<ErpFormPdfField> Fields, IReadOnlyList<ErpFormPdfTable>? Tables = null);

/// <summary>تولید PDF رسمی فرم‌ها (QuestPDF + Vazirmatn، RTL، ارقام فارسی/تاریخ شمسی از متن ورودی).</summary>
public static class ErpFormPdf
{
    public static byte[] Write(ErpFormPdfDocument document)
    {
        ErpGridPdf.EnsureFonts();
        var pdf = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(28);
                page.ContentFromRightToLeft();
                page.DefaultTextStyle(style => style.FontFamily("Vazirmatn").FontSize(10).FontColor("#1F2937"));

                page.Header().Column(header =>
                {
                    header.Item().Text(document.Title).FontSize(17).Bold();
                    if (!string.IsNullOrWhiteSpace(document.Subtitle)) header.Item().PaddingTop(2).Text(document.Subtitle).FontSize(9).FontColor("#5B6775");
                    header.Item().PaddingTop(6).LineHorizontal(1).LineColor("#CBD5E1");
                });

                page.Content().PaddingTop(12).Column(column =>
                {
                    column.Spacing(14);
                    column.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(0.34f);
                            columns.RelativeColumn(0.66f);
                        });
                        foreach (var field in document.Fields)
                        {
                            table.Cell().Background("#F3F6FA").BorderBottom(0.5f).BorderColor("#D6DEE8").Padding(6).Text(field.Label).Bold();
                            table.Cell().BorderBottom(0.5f).BorderColor("#D6DEE8").Padding(6).Text(field.Value ?? "—");
                        }
                    });
                    foreach (var section in document.Tables ?? [])
                    {
                        column.Item().Column(block =>
                        {
                            block.Spacing(4);
                            block.Item().Text(section.Title).FontSize(11).Bold();
                            block.Item().Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    for (var i = 0; i < section.Headers.Count; i++) columns.RelativeColumn();
                                });
                                table.Header(header =>
                                {
                                    foreach (var text in section.Headers)
                                    {
                                        header.Cell().Background("#EAF2FB").BorderBottom(0.75f).BorderColor("#9DB4CC")
                                            .PaddingVertical(5).PaddingHorizontal(4).Text(text).Bold();
                                    }
                                });
                                var striped = false;
                                foreach (var row in section.Rows)
                                {
                                    for (var i = 0; i < section.Headers.Count; i++)
                                    {
                                        var value = i < row.Count ? row[i] ?? "" : "";
                                        var cell = table.Cell();
                                        IContainer container = striped ? cell.Background("#F7F9FC") : cell;
                                        container.BorderBottom(0.5f).BorderColor("#D6DEE8").PaddingVertical(4).PaddingHorizontal(4).Text(value);
                                    }
                                    striped = !striped;
                                }
                            });
                            if (section.Summary is { Count: > 0 } summary)
                            {
                                block.Item().PaddingTop(2).AlignLeft().Column(totals =>
                                {
                                    totals.Spacing(2);
                                    foreach (var line in summary)
                                    {
                                        totals.Item().Text(text =>
                                        {
                                            text.Span(line.Label + ": ").FontColor("#5B6775");
                                            text.Span(line.Value ?? "").Bold();
                                        });
                                    }
                                });
                            }
                        });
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
        return pdf.GeneratePdf();
    }
}
