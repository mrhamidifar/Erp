using System.Globalization;
using System.Text;

namespace Erp.UI.Shared.Components;

/// <summary>ERP-074: نوع فیلتر ستون در ردیف هدر ErpDataGrid.</summary>
public enum ErpFilterKind { Text, Decimal, Date, Lookup }

/// <summary>تعریف فیلتر یک ستون داده (کلید ستون = Title؛ ستون‌های checkbox/actions تعریفی ندارند).</summary>
public sealed record ErpGridColumnFilter(string Title, string Field, ErpFilterKind Kind, IReadOnlyList<string> Operators, string? FacetField = null);

/// <summary>مقدار canonical یک فیلتر فعال (Field/Operator مطابق allowlist سرور: orderNumber/customerId/groupId/statusId/orderDate/totalQuantity).</summary>
public sealed record ErpGridFilterValue(string Field, string Operator, string Value, string? Value2 = null);

public sealed record ErpFilterChange(string Field, ErpGridFilterValue? Value);
public sealed record ErpFacetItem(long Id, string Label, int Count);
public sealed record ErpFacetResult(IReadOnlyList<ErpFacetItem> Items, int Total);

/// <summary>سری‌سازی/تجزیهٔ سیم فیلتر `field:op:value[|value2]` و برچسب فارسی عملگرها.</summary>
public static class ErpFilterWire
{
    public static readonly IReadOnlyList<string> TextOperators = ["contains", "equals"];
    public static readonly IReadOnlyList<string> DecimalOperators = ["equals", "lessThan", "lessOrEqual", "greaterThan", "greaterOrEqual", "between"];
    public static readonly IReadOnlyList<string> DateOperators = ["equals", "greaterOrEqual", "lessOrEqual", "between"];

    public static string OperatorLabel(string op) => op switch
    {
        "contains" => "شامل",
        "equals" => "برابر",
        "lessThan" => "کمتر از",
        "lessOrEqual" => "کمتر یا مساوی",
        "greaterThan" => "بیشتر از",
        "greaterOrEqual" => "بیشتر یا مساوی",
        "between" => "در بازهٔ",
        _ => op
    };

    public static string NormalizeDigits(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        var sb = new StringBuilder(value.Length);
        foreach (var c in value)
            sb.Append(c is >= '۰' and <= '۹' ? (char)('0' + (c - '۰')) : c is >= '٠' and <= '٩' ? (char)('0' + (c - '٠')) : c);
        return sb.ToString();
    }

    public static string? ToWire(IEnumerable<ErpGridFilterValue>? filters)
    {
        if (filters is null) return null;
        var parts = filters.Select(f => $"{f.Field}:{f.Operator}:{f.Value}" + (string.IsNullOrEmpty(f.Value2) ? "" : $"|{f.Value2}")).ToList();
        return parts.Count == 0 ? null : string.Join(';', parts);
    }

    public static IReadOnlyList<ErpGridFilterValue> Parse(string? raw)
    {
        var result = new List<ErpGridFilterValue>();
        if (string.IsNullOrWhiteSpace(raw)) return result;
        foreach (var part in raw.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var bits = part.Split(':', 3, StringSplitOptions.TrimEntries);
            if (bits.Length != 3) continue;
            string? value2 = null;
            var value = bits[2];
            if (bits[1] == "between")
            {
                var bounds = value.Split('|', StringSplitOptions.TrimEntries);
                if (bounds.Length != 2) continue;
                (value, value2) = (bounds[0], bounds[1]);
            }
            result.Add(new ErpGridFilterValue(bits[0], bits[1], value, value2));
        }
        return result;
    }

    public static string DateWire(DateTime value) => value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
