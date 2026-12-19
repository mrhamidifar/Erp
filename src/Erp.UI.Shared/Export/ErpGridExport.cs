using System.Collections;
using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using ClosedXML.Excel;
using Erp.UI.Shared.Desktop.State;
using MudBlazor;

namespace Erp.UI.Shared.Export;

/// <summary>ستون خروجی گرید: عنوان قابل نمایش + تابع استخراج متن سلول (هم‌شکل با آنچه کاربر در سلول می‌بیند).</summary>
public sealed record ErpExportColumn<T>(string Title, Func<T, string?> Value);

/// <summary>فایل خروجی آماده برای دانلود.</summary>
public sealed record ErpBrowserFile(string FileName, string MimeType, byte[] Bytes);

/// <summary>
/// رزولوشن ستون‌های خروجی و تولید فایل‌های Excel (.xlsx) برای گریدهای مشترک (ERP-074).
/// خروجی‌ها همیشه RTL هستند و متن سلول‌ها (ارقام فارسی / تاریخ شمسی) از خودِ همان ستون‌ها/دکمه‌ها می‌آیند.
/// </summary>
public static class ErpGridExport
{
    public const string ExcelMime = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private static readonly CultureInfo Persian = CultureInfo.GetCultureInfo("fa-IR");

    /// <summary>ستون‌های خروجی: ابتدا ExportColumns صریح؛ در نبود آن، از ستون‌های PropertyColumn رندرشدهٔ MudDataGrid.</summary>
    public static IReadOnlyList<ErpExportColumn<T>> ResolveColumns<T>(IReadOnlyList<ErpExportColumn<T>>? explicitColumns, MudDataGrid<T>? grid, IReadOnlyList<string>? visibleTitles = null)
    {
        if (explicitColumns is { Count: > 0 })
        {
            if (visibleTitles is null) return explicitColumns;
            var byTitle = explicitColumns.GroupBy(c => c.Title, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
            return [.. visibleTitles.Where(byTitle.ContainsKey).Distinct(StringComparer.Ordinal).Select(t => byTitle[t])];
        }
        return grid is null ? [] : AutoColumns(grid, visibleTitles);
    }

    private static IReadOnlyList<ErpExportColumn<T>> AutoColumns<T>(MudDataGrid<T> grid, IReadOnlyList<string>? visibleTitles)
    {
        var field = typeof(MudDataGrid<T>).GetField("RenderedColumns", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        if (field?.GetValue(grid) is not IEnumerable rendered) return [];
        var result = new List<ErpExportColumn<T>>();
        foreach (var column in rendered)
        {
            if (column is null) continue;
            var type = column.GetType();
            if (visibleTitles is null ? Hidden(type, column) : !visibleTitles.Contains(ColumnTitleOf(type, column) ?? "", StringComparer.Ordinal)) continue;
            var title = type.GetProperty("Title")?.GetValue(column) as string;
            if (string.IsNullOrWhiteSpace(title)) title = type.GetProperty("PropertyName")?.GetValue(column) as string;
            var property = type.GetProperty("Property")?.GetValue(column);
            if (title is null || property is null) continue; // ستون‌های Template (اقدامات و …) ستون خروجی خودکار نیستند
            var format = type.GetProperty("Format")?.GetValue(column);
            result.Add(new ErpExportColumn<T>(title, item => FormatCell(Read(property, item), format)));
        }
        if (visibleTitles is not null)
        {
            var order = visibleTitles.Select((t, i) => (t, i)).GroupBy(x => x.t, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First().i, StringComparer.Ordinal);
            result = [.. result.Where(c => order.ContainsKey(c.Title)).OrderBy(c => order[c.Title])];
        }
        return result;
    }

    private static string? ColumnTitleOf(Type type, object column)
    {
        var title = type.GetProperty("Title")?.GetValue(column) as string;
        if (!string.IsNullOrWhiteSpace(title)) return title;
        var propertyName = type.GetProperty("PropertyName")?.GetValue(column) as string;
        return string.IsNullOrWhiteSpace(propertyName) || Guid.TryParse(propertyName, out _) ? null : propertyName;
    }

    private static bool Hidden(Type type, object column)
    {
        var state = type.GetProperty("HiddenState", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(column);
        if (state is not null && state.GetType().GetProperty("Value")?.GetValue(state) is bool hiddenState) return hiddenState;
        var prop = type.GetProperty("Hidden", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        return prop?.GetValue(column) is true;
    }

    private static object? Read<T>(object accessor, T item)
    {
        if (accessor is LambdaExpression lambda) return lambda.Compile().DynamicInvoke(item);
        if (accessor is Delegate del) return del.DynamicInvoke(item);
        return null;
    }

    /// <summary>قالب‌بندی پیش‌فرض مقدار خام ستون‌های PropertyColumn (ارقام فارسی، تاریخ شمسی).</summary>
    public static string FormatCell(object? value, object? columnFormat = null)
    {
        if (columnFormat is Delegate formatter)
        {
            try { return PersianDigits.Format(Convert.ToString(formatter.DynamicInvoke(value), Persian) ?? ""); }
            catch { /* به قالب‌بندی پیش‌فرض برگرد */ }
        }
        return DefaultText(value);
    }

    public static string DefaultText(object? value) => value switch
    {
        null => "",
        string text => PersianDigits.Format(text),
        bool flag => flag ? "بله" : "خیر",
        DateOnly date => PersianDigits.Format(date.ToString("yyyy/MM/dd", Persian)),
        DateTime moment => PersianDigits.Format(moment.ToString("yyyy/MM/dd", Persian)),
        byte or short or int or long or float or double or decimal => PersianDigits.Format(FormatNumber(value)),
        _ => PersianDigits.Format(Convert.ToString(value, Persian) ?? "")
    };

    private static string FormatNumber(object value) => value switch
    {
        decimal d => d.ToString("#,0.####", Persian),
        double d => d.ToString("#,0.####", Persian),
        float f => f.ToString("#,0.####", Persian),
        _ => Convert.ToString(value, Persian) ?? ""
    };

    /// <summary>ساخت فایل .xlsx (RTL، هدر چسبان و پررنگ) از عنوان‌ها و ردیف‌های متنی.</summary>
    public static byte[] WriteXlsx(string sheetName, IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<string?>> rows)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add(SheetName(sheetName));
        sheet.RightToLeft = true;
        for (var c = 0; c < headers.Count; c++) sheet.Cell(1, c + 1).Value = headers[c];
        var header = sheet.Range(1, 1, 1, Math.Max(headers.Count, 1));
        header.Style.Font.Bold = true;
        header.Style.Fill.BackgroundColor = XLColor.FromHtml("#EAF2FB");
        header.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
        var row = 2;
        foreach (var values in rows)
        {
            for (var c = 0; c < headers.Count; c++) sheet.Cell(row, c + 1).Value = c < values.Count ? values[c] ?? "" : "";
            row++;
        }
        sheet.SheetView.FreezeRows(1);
        if (headers.Count > 0) sheet.Columns().AdjustToContents();
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public static string FileName(string? title, string extension)
    {
        var stem = string.IsNullOrWhiteSpace(title) ? "خروجی" : title.Trim();
        foreach (var invalid in Path.GetInvalidFileNameChars()) stem = stem.Replace(invalid, '-');
        return $"{stem}_{DateTime.Now:yyyyMMdd-HHmmss}.{extension}";
    }

    private static string SheetName(string name)
    {
        var invalid = new[] { ':', '\\', '/', '?', '*', '[', ']' };
        var clean = (name ?? "").Trim();
        foreach (var c in invalid) clean = clean.Replace(c, ' ');
        if (clean.Length == 0) clean = "خروجی";
        return clean.Length > 31 ? clean[..31] : clean;
    }
}
