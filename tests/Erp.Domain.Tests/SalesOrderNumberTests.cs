using System.Globalization;
using Erp.Domain.Sales;

namespace Erp.Domain.Tests;

public sealed class SalesOrderNumberTests
{
    [Theory]
    [InlineData(2025, 3, 20, 1403, 366)]
    [InlineData(2025, 3, 21, 1404, 1)]
    [InlineData(2026, 12, 13, 1405, 268)]
    public void Header_uses_actual_Persian_day_and_ASCII_digits(int y, int m, int d, int year, int day)
    {
        var date = new DateOnly(y, m, d);
        var calendar = new PersianCalendar();
        Assert.Equal(day, calendar.GetDayOfYear(date.ToDateTime(TimeOnly.MinValue)));
        Assert.Equal(year, SalesOrderNumber.Year(date));
        var number = SalesOrderNumber.Header(date, 1);
        Assert.Equal($"{year % 100:D2}{day:D3}0001", number);
        Assert.Equal(9, number.Length);
        Assert.All(number, c => Assert.InRange(c, '0', '9'));
        Assert.Equal(number + "99", SalesOrderNumber.Item(number, 99));
    }

    [Fact]
    public void Actual_clock_generates_nine_and_eleven_ASCII_digits()
    {
        var date = DateOnly.FromDateTime(TimeProvider.System.GetUtcNow().UtcDateTime);
        var header = SalesOrderNumber.Header(date, 1);
        var item = SalesOrderNumber.Item(header, 1);
        Assert.Matches("^[0-9]{9}$", header);
        Assert.Matches("^[0-9]{11}$", item);
        Console.WriteLine($"UTC date={date:yyyy-MM-dd}; Persian year={SalesOrderNumber.Year(date)}; header={header}; item={item}");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10000)]
    public void Counter_cannot_overflow(int counter) => Assert.Throws<ArgumentOutOfRangeException>(() => SalesOrderNumber.Header(new(2026, 12, 13), counter));

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    public void Ordinal_cannot_overflow(int ordinal) => Assert.Throws<ArgumentOutOfRangeException>(() => SalesOrderNumber.Item("052680001", ordinal));
}
