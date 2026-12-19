using System.Globalization;

using Erp.Domain.Common.Auditing;
namespace Erp.Domain.Sales;

public static class SalesOrderNumber
{
    public static int Year(DateOnly date) => new PersianCalendar().GetYear(date.ToDateTime(TimeOnly.MinValue));

    public static string Header(DateOnly date, int counter)
    {
        if (counter is < 1 or > 9999) throw new ArgumentOutOfRangeException(nameof(counter));
        var value = date.ToDateTime(TimeOnly.MinValue);
        var calendar = new PersianCalendar();
        return string.Create(CultureInfo.InvariantCulture, $"{calendar.GetYear(value) % 100:D2}{calendar.GetDayOfYear(value):D3}{counter:D4}");
    }

    public static string Item(string header, int ordinal)
    {
        if (header.Length != 9 || header.Any(c => c is < '0' or > '9')) throw new ArgumentException("Header must contain nine ASCII digits.", nameof(header));
        if (ordinal is < 1 or > 99) throw new ArgumentOutOfRangeException(nameof(ordinal));
        return header + ordinal.ToString("D2", CultureInfo.InvariantCulture);
    }
}

public sealed class SalesOrderYearCounter : AuditedEntity
{
    public int Id { get; set; }
    public int PersianYear { get; set; }
    public int LastValue { get; set; }
}
