using Bunit;
using Erp.Contracts.Sales;
using Erp.UI.Shared.Sales;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;

namespace Erp.UI.Shared.Tests;

public sealed class SalesChangeNotifierTests
{
    [Fact]
    public void Notifier_raises_Changed()
    {
        var notifier = new SalesChangeNotifier();
        var fired = 0;
        notifier.Changed += () => fired++;
        notifier.NotifyChanged();
        Assert.Equal(1, fired);
    }

    [Fact]
    public async Task Open_sales_list_reloads_grid_when_change_is_notified()
    {
        var api = new SalesOrderInteractionTests.FakeSalesApi();
        var notifier = new SalesChangeNotifier();
        await using var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddMudServices();
        ctx.Services.AddSingleton<ISalesApi>(api);
        ctx.Services.AddSingleton<ISalesChangeNotifier>(notifier);
        var cut = ctx.Render<SalesOrderListWindow>();
        cut.WaitForAssertion(() => Assert.Contains(api.Paths, p => p.StartsWith("/api/sales/orders?", StringComparison.Ordinal)));
        var before = api.Paths.Count(p => p.StartsWith("/api/sales/orders?", StringComparison.Ordinal));
        await cut.InvokeAsync(() => notifier.NotifyChanged());
        cut.WaitForAssertion(() => Assert.True(api.Paths.Count(p => p.StartsWith("/api/sales/orders?", StringComparison.Ordinal)) > before));
    }
}
