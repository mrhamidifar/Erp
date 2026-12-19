using Bunit;
using Erp.Contracts.Sales;
using Erp.UI.Shared.Desktop;
using Erp.UI.Shared.Desktop.State;
using Erp.UI.Shared.Registry;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;

namespace Erp.UI.Shared.Tests;

public sealed class PaletteRecordSearchTests
{
    [Fact]
    public async Task Palette_lists_order_record_for_order_number_query()
    {
        var api = new SalesOrderInteractionTests.FakeSalesApi();
        await using var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddMudServices();
        ctx.Services.AddSingleton<IWindowRegistry>(new InMemoryWindowRegistry());
        ctx.Services.AddSingleton<DesktopState>(new DesktopState());
        ctx.Services.AddSingleton<ISalesApi>(api);
        var cut = ctx.Render<ErpCommandPalette>(p => p.Add(x => x.Visible, true));
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("input")));
        cut.Find("input").Input("052680001");
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll("[data-record]")));
        Assert.Contains("۰۵۲۶۸۰۰۰۱", cut.Find("[data-record]").TextContent);
        Assert.Contains(api.Paths, p => p.Contains("orderNumber=052680001", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Palette_lists_records_for_customer_name_query()
    {
        var api = new SalesOrderInteractionTests.FakeSalesApi();
        await using var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddMudServices();
        ctx.Services.AddSingleton<IWindowRegistry>(new InMemoryWindowRegistry());
        ctx.Services.AddSingleton<DesktopState>(new DesktopState());
        ctx.Services.AddSingleton<ISalesApi>(api);
        var cut = ctx.Render<ErpCommandPalette>(p => p.Add(x => x.Visible, true));
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("input")));
        cut.Find("input").Input("آزمایشی");
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll("[data-record]")));
        Assert.Contains(api.Paths, p => p.Contains("customerId=20001", StringComparison.Ordinal));
    }
}
