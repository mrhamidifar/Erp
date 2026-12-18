using Bunit;
using Erp.UI.Shared.Components;
using Erp.UI.Shared.Desktop.State;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;

namespace Erp.UI.Shared.Tests;

public sealed class HelpersAndNotificationsTests
{
    private sealed class RecordingNotifier : IErpNotifier
    {
        public List<string> Messages { get; } = [];
        public void Success(string message) => Messages.Add("success:" + message);
        public void Error(string message) => Messages.Add("error:" + message);
        public void Warning(string message) => Messages.Add("warning:" + message);
        public void Info(string message) => Messages.Add("info:" + message);
    }

    [Fact]
    public void Recent_store_keeps_latest_windows_and_counts_records()
    {
        var store = new RecentActivityStore();
        store.WindowOpened("sales-order");
        store.WindowOpened("sales-order-list");
        store.WindowOpened("sales-order");
        Assert.Equal(new[] { "sales-order", "sales-order-list" }, store.RecentWindows);
        store.RecordOpened(13, "سفارش ۰۵۲۶۹۰۰۱۱");
        store.RecordOpened(13, "سفارش ۰۵۲۶۹۰۰۱۱");
        store.RecordOpened(7, "سفارش ۰۵۲۶۸۰۰۰۱");
        var top = store.TopRecords;
        Assert.Equal(13, top[0].Id);
        Assert.Equal(2, top[0].Count);
        Assert.Equal(7, top[1].Id);
    }

    [Fact]
    public async Task Crud_page_raises_global_notification_once_per_message()
    {
        var notifier = new RecordingNotifier();
        await using var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddMudServices();
        ctx.Services.AddSingleton<IErpNotifier>(notifier);
        var cut = ctx.Render<ErpCrudPage>(p => p
            .Add(x => x.Title, "فرم")
            .Add(x => x.NotifyMessage, "ذخیره شد")
            .Add(x => x.NotifySeverity, Severity.Success));
        cut.Render(p => p
            .Add(x => x.Title, "فرم")
            .Add(x => x.NotifyMessage, "ذخیره شد")
            .Add(x => x.NotifySeverity, Severity.Success));
        Assert.Equal(new[] { "success:ذخیره شد" }, notifier.Messages);
    }

    [Fact]
    public void Mud_notifier_is_silent_without_snackbar()
    {
        var notifier = new MudErpNotifier(null);
        notifier.Success("x");
        notifier.Error("y");
        notifier.Warning("z");
        notifier.Info("w");
    }
}
