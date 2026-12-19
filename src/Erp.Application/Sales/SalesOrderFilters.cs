using System.Globalization;
using System.Text;
using Erp.Contracts.Sales;

namespace Erp.Application.Sales;

/// <summary>ERP-074 typed allowlist contract for server-side column filters (no raw SQL/expressions).</summary>
public enum SalesOrderFilterField { OrderNumber, CustomerId, GroupId, StatusId, OrderDate, TotalQuantity }

public enum SalesOrderFilterOperator { Contains, Equals, LessThan, LessOrEqual, GreaterThan, GreaterOrEqual, Between }

public sealed record SalesOrderFilter(SalesOrderFilterField Field, SalesOrderFilterOperator Operator, string Value, string? Value2 = null);

public static class SalesOrderFilterContract
{
    public const int MaxFilters = 20;
    public const int MaxRawLength = 2000;

    public static string WireName(SalesOrderFilterField field) => field switch
    {
        SalesOrderFilterField.OrderNumber => "orderNumber",
        SalesOrderFilterField.CustomerId => "customerId",
        SalesOrderFilterField.GroupId => "groupId",
        SalesOrderFilterField.StatusId => "statusId",
        SalesOrderFilterField.OrderDate => "orderDate",
        SalesOrderFilterField.TotalQuantity => "totalQuantity",
        _ => throw new ArgumentOutOfRangeException(nameof(field))
    };

    public static string WireName(SalesOrderFilterOperator op) => op switch
    {
        SalesOrderFilterOperator.Contains => "contains",
        SalesOrderFilterOperator.Equals => "equals",
        SalesOrderFilterOperator.LessThan => "lessThan",
        SalesOrderFilterOperator.LessOrEqual => "lessOrEqual",
        SalesOrderFilterOperator.GreaterThan => "greaterThan",
        SalesOrderFilterOperator.GreaterOrEqual => "greaterOrEqual",
        SalesOrderFilterOperator.Between => "between",
        _ => throw new ArgumentOutOfRangeException(nameof(op))
    };

    public static IReadOnlyList<SalesOrderFilterOperator> AllowedOperators(SalesOrderFilterField field) => field switch
    {
        SalesOrderFilterField.OrderNumber => [SalesOrderFilterOperator.Contains, SalesOrderFilterOperator.Equals],
        SalesOrderFilterField.CustomerId or SalesOrderFilterField.GroupId or SalesOrderFilterField.StatusId => [SalesOrderFilterOperator.Equals],
        SalesOrderFilterField.OrderDate => [SalesOrderFilterOperator.Equals, SalesOrderFilterOperator.LessOrEqual, SalesOrderFilterOperator.GreaterOrEqual, SalesOrderFilterOperator.Between],
        SalesOrderFilterField.TotalQuantity => [SalesOrderFilterOperator.Equals, SalesOrderFilterOperator.LessThan, SalesOrderFilterOperator.LessOrEqual, SalesOrderFilterOperator.GreaterThan, SalesOrderFilterOperator.GreaterOrEqual, SalesOrderFilterOperator.Between],
        _ => []
    };

    public static SalesOrderFilterField MapFacetField(string field) => field switch
    {
        "customer" => SalesOrderFilterField.CustomerId,
        "group" => SalesOrderFilterField.GroupId,
        "status" => SalesOrderFilterField.StatusId,
        _ => throw new SalesValidationException("فیلتر نامعتبر است: ستون facet مجاز نیست.")
    };

    /// <summary>Parse and validate the wire filter list; returns canonical typed filters (AND).</summary>
    public static IReadOnlyList<SalesOrderFilter> Parse(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return [];
        if (raw.Length > MaxRawLength)
            throw new SalesValidationException("فیلتر نامعتبر است: طول فیلتر بیش از حد مجاز است.");
        var parts = raw.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length > MaxFilters)
            throw new SalesValidationException($"فیلتر نامعتبر است: حداکثر {MaxFilters} فیلتر مجاز است.");
        var result = new List<SalesOrderFilter>(parts.Length);
        foreach (var part in parts)
        {
            var bits = part.Split(':', 3, StringSplitOptions.TrimEntries);
            if (bits.Length != 3)
                throw new SalesValidationException("فیلتر نامعتبر است: قالب فیلتر باید field:operator:value باشد.");
            var field = bits[0] switch
            {
                "orderNumber" => SalesOrderFilterField.OrderNumber,
                "customerId" => SalesOrderFilterField.CustomerId,
                "groupId" => SalesOrderFilterField.GroupId,
                "statusId" => SalesOrderFilterField.StatusId,
                "orderDate" => SalesOrderFilterField.OrderDate,
                "totalQuantity" => SalesOrderFilterField.TotalQuantity,
                _ => throw new SalesValidationException($"فیلتر نامعتبر است: فیلد «{bits[0]}» مجاز نیست.")
            };
            var op = bits[1] switch
            {
                "contains" => SalesOrderFilterOperator.Contains,
                "equals" => SalesOrderFilterOperator.Equals,
                "lessThan" => SalesOrderFilterOperator.LessThan,
                "lessOrEqual" => SalesOrderFilterOperator.LessOrEqual,
                "greaterThan" => SalesOrderFilterOperator.GreaterThan,
                "greaterOrEqual" => SalesOrderFilterOperator.GreaterOrEqual,
                "between" => SalesOrderFilterOperator.Between,
                _ => throw new SalesValidationException($"فیلتر نامعتبر است: عملگر «{bits[1]}» مجاز نیست.")
            };
            if (!AllowedOperators(field).Contains(op))
                throw new SalesValidationException($"فیلتر نامعتبر است: عملگر «{bits[1]}» برای فیلد «{bits[0]}» مجاز نیست.");
            result.Add(Validate(field, op, bits[2]));
        }
        return result;
    }

    private static SalesOrderFilter Validate(SalesOrderFilterField field, SalesOrderFilterOperator op, string rawValue)
    {
        var valueError = new SalesValidationException($"فیلتر نامعتبر است: مقدار فیلد «{WireName(field)}» معتبر نیست.");
        if (op == SalesOrderFilterOperator.Between)
        {
            var bounds = rawValue.Split('|', StringSplitOptions.TrimEntries);
            if (bounds.Length != 2 || bounds[0].Length == 0 || bounds[1].Length == 0) throw valueError;
            var (first, second) = field switch
            {
                SalesOrderFilterField.OrderDate => (ParseDate(bounds[0], valueError).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), ParseDate(bounds[1], valueError).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
                SalesOrderFilterField.TotalQuantity => (ParseDecimal(bounds[0], valueError).ToString(CultureInfo.InvariantCulture), ParseDecimal(bounds[1], valueError).ToString(CultureInfo.InvariantCulture)),
                _ => throw new SalesValidationException($"فیلتر نامعتبر است: عملگر between برای فیلد «{WireName(field)}» مجاز نیست.")
            };
            if (field == SalesOrderFilterField.OrderDate ? string.CompareOrdinal(first, second) > 0 : decimal.Parse(first, CultureInfo.InvariantCulture) > decimal.Parse(second, CultureInfo.InvariantCulture))
                throw new SalesValidationException("فیلتر نامعتبر است: ابتدای بازه نباید بعد از انتهای آن باشد.");
            return new SalesOrderFilter(field, op, first, second);
        }
        var normalized = field switch
        {
            SalesOrderFilterField.OrderNumber => ValidateNumber(rawValue, valueError),
            SalesOrderFilterField.CustomerId or SalesOrderFilterField.GroupId => ParseLong(rawValue, valueError).ToString(CultureInfo.InvariantCulture),
            SalesOrderFilterField.StatusId => ParseInt(rawValue, valueError).ToString(CultureInfo.InvariantCulture),
            SalesOrderFilterField.OrderDate => ParseDate(rawValue, valueError).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            SalesOrderFilterField.TotalQuantity => ParseDecimal(rawValue, valueError).ToString(CultureInfo.InvariantCulture),
            _ => throw valueError
        };
        return new SalesOrderFilter(field, op, normalized);
    }

    private static string ValidateNumber(string raw, SalesValidationException error)
    {
        var s = NormalizeDigits(raw).Trim();
        if (s.Length == 0 || s.Length > 50 || s.Any(char.IsControl)) throw error;
        return s;
    }

    private static DateOnly ParseDate(string raw, SalesValidationException error) =>
        DateOnly.TryParseExact(NormalizeDigits(raw).Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : throw error;

    private static decimal ParseDecimal(string raw, SalesValidationException error) =>
        decimal.TryParse(NormalizeDigits(raw).Trim(), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var d) ? d : throw error;

    private static long ParseLong(string raw, SalesValidationException error) =>
        long.TryParse(NormalizeDigits(raw).Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var v) && v > 0 ? v : throw error;

    private static int ParseInt(string raw, SalesValidationException error) =>
        int.TryParse(NormalizeDigits(raw).Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var v) && v > 0 ? v : throw error;

    public static string NormalizeDigits(string value)
    {
        var sb = new StringBuilder(value.Length);
        foreach (var c in value)
            sb.Append(c is >= '۰' and <= '۹' ? (char)('0' + (c - '۰')) : c is >= '٠' and <= '٩' ? (char)('0' + (c - '٠')) : c);
        return sb.ToString();
    }

    /// <summary>Canonical wire serialization used in URLs and saved views.</summary>
    public static string ToWire(IEnumerable<SalesOrderFilter> filters) => string.Join(';', filters.Select(f =>
        $"{WireName(f.Field)}:{WireName(f.Operator)}:{f.Value}" + (f.Value2 is null ? "" : $"|{f.Value2}")));

    public static IReadOnlyList<SalesOrderFilter> WithoutField(IReadOnlyList<SalesOrderFilter> filters, SalesOrderFilterField field) =>
        filters.Where(f => f.Field != field).ToList();
}
