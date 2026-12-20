using Erp.Domain.Sales;

namespace Erp.Domain.Tests;

public sealed class SalesOrderTests
{
    [Fact]
    public void Order_requires_positive_quantity()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => SalesOrderItem.Create(42, 0, 1, null));
    }

    [Fact]
    public void Item_has_optional_requested_ship_date_and_priority_with_legacy_defaults()
    {
        var legacy = SalesOrderItem.Create(42, 2, 1, null);
        Assert.Null(legacy.SalesRequestedShipByDate);
        Assert.False(legacy.IsPriority);

        var past = new DateOnly(2019, 5, 6);
        var item = SalesOrderItem.Create(42, 2, 1, "خط", past, true);
        Assert.Equal(past, item.SalesRequestedShipByDate);
        Assert.True(item.IsPriority);

        item.IsPriority = false;
        item.SalesRequestedShipByDate = null;
        Assert.Null(item.SalesRequestedShipByDate);
        Assert.False(item.IsPriority);
    }
}
