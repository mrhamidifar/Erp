using Erp.UI.Shared.Desktop.State;

namespace Erp.UI.Shared.Export;

/// <summary>Builds grid export files from already-resolved visible columns and rows (no UI/download concern).</summary>
public static class ErpGridExportRunner
{
    public static ErpBrowserFile BuildExcel<T>(string? title, IReadOnlyList<ErpExportColumn<T>> columns, IReadOnlyList<T> rows)
    {
        var headers = columns.Select(c => c.Title).ToList();
        var values = rows.Select(row => (IReadOnlyList<string?>)columns.Select(c => c.Value(row)).ToList()).ToList();
        var bytes = ErpGridExport.WriteXlsx(title ?? "خروجی", headers, values);
        return new ErpBrowserFile(ErpGridExport.FileName(title ?? "خروجی", "xlsx"), ErpGridExport.ExcelMime, bytes);
    }

    public static ErpBrowserFile BuildRowExcel<T>(string? title, T row, IReadOnlyList<ErpExportColumn<T>> columns)
    {
        var headers = columns.Select(c => c.Title).ToList();
        var values = columns.Select(c => c.Value(row)).ToList();
        var bytes = ErpGridExport.WriteXlsx(title ?? "خروجی", headers, [(IReadOnlyList<string?>)values]);
        return new ErpBrowserFile(ErpGridExport.FileName(title ?? "خروجی", "xlsx"), ErpGridExport.ExcelMime, bytes);
    }

    public static ErpBrowserFile BuildBulkExcel<T>(string? title, IReadOnlyList<T> rows, IReadOnlyList<ErpExportColumn<T>> columns)
    {
        var headers = columns.Select(c => c.Title).ToList();
        var values = rows.Select(row => (IReadOnlyList<string?>)columns.Select(c => c.Value(row)).ToList()).ToList();
        var bytes = ErpGridExport.WriteXlsx(title ?? "خروجی", headers, values);
        return new ErpBrowserFile(ErpGridExport.FileName(title, "xlsx"), ErpGridExport.ExcelMime, bytes);
    }

    public static ErpBrowserFile BuildPdf<T>(string? title, IReadOnlyList<ErpExportColumn<T>> columns, IReadOnlyList<T> rows)
    {
        var headers = columns.Select(c => c.Title).ToList();
        var values = rows.Select(row => (IReadOnlyList<string?>)columns.Select(c => c.Value(row)).ToList()).ToList();
        var caption = "تاریخ گزارش: " + PersianDigits.Format(DateTime.Now.ToString("yyyy/MM/dd HH:mm", System.Globalization.CultureInfo.GetCultureInfo("fa-IR")));
        var bytes = ErpGridPdf.Write(title ?? "خروجی", headers, values, caption);
        return new ErpBrowserFile(ErpGridExport.FileName(title ?? "خروجی", "pdf"), ErpGridPdf.PdfMime, bytes);
    }
}
