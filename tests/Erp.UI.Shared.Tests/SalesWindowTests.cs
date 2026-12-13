using Erp.UI.Shared.Registry;

namespace Erp.UI.Shared.Tests;
public sealed class SalesWindowTests
{
    [Fact]
    public async Task Sales_order_window_is_registered_with_sales_permission()
    {
        var windows = await new InMemoryWindowRegistry().GetWindowsAsync(default);
        var sales = Assert.Single(windows, x => x.Code == "sales-order");
        Assert.Equal("sales.orders.sales_order", sales.PermissionKey);
        Assert.Equal("برنامه‌ریزی", sales.ModulePath);
        Assert.Equal("اعلام نیاز فروش", sales.Title);
        Assert.True(sales.DefaultSize.Width >= 1200);
        Assert.True(sales.DefaultSize.Height >= 800);
    }
}
