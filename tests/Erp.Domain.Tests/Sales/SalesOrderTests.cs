using Erp.Domain.Sales;

namespace Erp.Domain.Tests;

public sealed class SalesOrderTests
{
    [Fact]
    public void Order_requires_positive_quantity()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => SalesOrderItem.Create(42, 0, 1, null));
    }
}
