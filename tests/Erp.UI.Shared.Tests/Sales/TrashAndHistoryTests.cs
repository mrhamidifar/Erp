using Bunit;
using Erp.Contracts.Sales;
using Erp.UI.Shared.Sales;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;

namespace Erp.UI.Shared.Tests;

public sealed class TrashAndHistoryTests
{
    private static (BunitContext ctx, SalesOrderInteractionTests.FakeSalesApi api) Context()
    {
        var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddMudServices();
        var api = new SalesOrderInteractionTests.FakeSalesApi();
        ctx.Services.AddSingleton<ISalesApi>(api);
        return (ctx, api);
    }

    [Fact]
    public async Task Trash_window_lists_deleted_rows_and_restores()
    {
        var (ctx, api) = Context();
        await using var _ = ctx;
        var cut = ctx.Render<SalesTrashWindow>();
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll("tbody tr")));
        Assert.Contains("۰۵۲۶۸۰۰۰۹", cut.Markup);
        Assert.Contains("مشتری حذف‌شده", cut.Markup);
        await cut.InvokeAsync(() => cut.Find("[data-restore]").Click());
        cut.WaitForAssertion(() => Assert.Equal(555, api.RestoredId));
        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll("[data-restore]")));
    }

    [Fact]
    public async Task List_history_button_opens_audit_panel()
    {
        var (ctx, api) = Context();
        await using var _ = ctx;
        var cut = ctx.Render<SalesOrderListWindow>();
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("tbody tr")));
        await cut.InvokeAsync(() => cut.Find("[data-history]").Click());
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("[data-history-panel]")));
        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll("[data-history-row]").Count));
        Assert.Contains("ایجاد", cut.Find("[data-history-panel]").TextContent);
        Assert.Contains("اصلاح", cut.Find("[data-history-panel]").TextContent);
        await cut.InvokeAsync(() => cut.Find("[data-history-close]").Click());
        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll("[data-history-panel]")));
    }
}
