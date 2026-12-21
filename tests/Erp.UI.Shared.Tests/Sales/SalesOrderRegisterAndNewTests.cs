using Bunit;
using Erp.Contracts.Sales;
using Erp.UI.Shared.Components;
using Erp.UI.Shared.Forms;
using Erp.UI.Shared.Sales;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Extensions;
using MudBlazor.Services;
using System.Globalization;

namespace Erp.UI.Shared.Tests;

public sealed class SalesOrderRegisterAndNewTests
{
    private static BunitContext Context(SalesOrderInteractionTests.FakeSalesApi api, SalesChangeNotifier? notifier = null)
    {
        var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddMudServices();
        ctx.Services.AddSingleton<ISalesApi>(api);
        if (notifier is not null) ctx.Services.AddSingleton<ISalesChangeNotifier>(notifier);
        return ctx;
    }

    private static List<IRenderedComponent<MudCheckBox<bool>>> PriorityBoxes(IRenderedComponent<SalesOrderWindow> cut) =>
        cut.FindComponents<MudCheckBox<bool>>().ToList();

    private static List<IRenderedComponent<ErpDatePicker>> DeliveryDatePickers(IRenderedComponent<SalesOrderWindow> cut) =>
        cut.FindComponents<ErpDatePicker>().Where(x => x.Instance.Label == "تاریخ تحویل").ToList();

    private static ErpDatePicker OrderDatePicker(IRenderedComponent<SalesOrderWindow> cut) =>
        cut.FindComponents<ErpDatePicker>().Single(x => x.Instance.Label == "تاریخ سفارش").Instance;

    private static string NumberFieldValue(IRenderedComponent<SalesOrderWindow> cut) =>
        cut.FindComponents<MudTextField<string>>().Single(x => x.Instance.Label == "شماره سفارش").Find("input").GetAttribute("value") ?? "";

    private static async Task FillMinimalAsync(IRenderedComponent<SalesOrderWindow> cut, SalesOrderInteractionTests.FakeSalesApi api, bool withExtraFields = false)
    {
        var customer = cut.FindComponents<MudAutocomplete<SalesLookup>>()[0];
        await cut.InvokeAsync(() => customer.Instance.ValueChanged.InvokeAsync(new SalesLookup(20001, "مشتری آزمایشی", "C-01")));
        var salesType = cut.FindComponents<MudSelect<int?>>().Single(x => x.Instance.Label == "نوع فروش");
        await cut.InvokeAsync(() => salesType.Instance.ValueChanged.InvokeAsync((int?)1));
        var group = cut.FindComponents<MudSelect<long?>>().Single();
        await cut.InvokeAsync(() => group.Instance.ValueChanged.InvokeAsync((long?)997));
        var product = cut.FindComponents<MudAutocomplete<SalesProductLookup>>()[0];
        await cut.InvokeAsync(() => product.Instance.ValueChanged.InvokeAsync(api.Products[0]));
        cut.Find("input[data-quantity]").Input("۲٫۵");
        if (withExtraFields)
        {
            await cut.InvokeAsync(() => DeliveryDatePickers(cut)[0].Instance.ValueChanged.InvokeAsync(new DateTime(2026, 5, 6)));
            await cut.InvokeAsync(() => PriorityBoxes(cut)[0].Instance.ValueChanged.InvokeAsync(true));
            await cut.InvokeAsync(() => cut.FindComponents<MudTextField<string>>().Single(x => x.Instance.Label == "توضیحات سفارش").Instance.ValueChanged.InvokeAsync("یادداشت سربرگ"));
        }
    }

    private static async Task AssertBlankCreateFormAsync(IRenderedComponent<SalesOrderWindow> cut)
    {
        Assert.Single(cut.FindAll("tbody tr"));
        Assert.Equal("", NumberFieldValue(cut));
        Assert.Null(cut.FindComponents<MudAutocomplete<SalesLookup>>()[0].Instance.GetState(x => x.Value));
        Assert.Null(cut.FindComponents<MudSelect<long?>>().Single().Instance.GetState(x => x.Value));
        Assert.Null(cut.FindComponents<MudSelect<int?>>().Single(x => x.Instance.Label == "نوع فروش").Instance.GetState(x => x.Value));
        Assert.Equal("", cut.FindComponents<MudTextField<string>>().Single(x => x.Instance.Label == "توضیحات سفارش").Find("input").GetAttribute("value") ?? "");
        Assert.Equal(DateTime.Today, OrderDatePicker(cut).Value!.Value.Date);
        Assert.False(PriorityBoxes(cut)[0].Instance.GetState(x => x.Value));
        Assert.Null(DeliveryDatePickers(cut)[0].Instance.Value);
        Assert.False(cut.Find("input[data-quantity]").HasAttribute("disabled"));
        Assert.Empty(cut.FindAll("[data-dirty-dot]"));
        Assert.DoesNotContain("شماره قلم", cut.Find("thead").TextContent);
    }

    [Fact]
    public async Task Register_and_new_twice_posts_two_server_numbered_orders_and_resets_after_each()
    {
        var api = new SalesOrderInteractionTests.FakeSalesApi { CreateOrderNumberFactory = n => $"05268000{n}" };
        var notifier = new SalesChangeNotifier();
        var notifications = 0;
        notifier.Changed += () => notifications++;
        await using var ctx = Context(api, notifier);
        var cut = ctx.Render<SalesOrderWindow>();
        await FillMinimalAsync(cut, api, withExtraFields: true);
        Assert.False(cut.Find("[data-register-new]").HasAttribute("disabled"));

        cut.Find("[data-register-new]").Click();
        cut.WaitForAssertion(() => Assert.Equal(1, api.CreateAttempts));
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll("tbody tr")));
        Assert.Equal("", api.CreateRequests[0].OrderNumber);
        Assert.Contains("۰۵۲۶۸۰۰۰۱", cut.Markup);
        Assert.Equal("", NumberFieldValue(cut));
        await AssertBlankCreateFormAsync(cut);
        Assert.Equal(1, notifications);

        await FillMinimalAsync(cut, api);
        cut.Find("[data-register-new]").Click();
        cut.WaitForAssertion(() => Assert.Equal(2, api.CreateAttempts));
        cut.WaitForAssertion(() => Assert.Contains("۰۵۲۶۸۰۰۰۲", cut.Markup));
        Assert.Equal("", api.CreateRequests[1].OrderNumber);
        Assert.Equal("", NumberFieldValue(cut));
        await AssertBlankCreateFormAsync(cut);
        Assert.Equal(2, notifications);
        Assert.Null(api.Updated);
    }

    [Fact]
    public async Task Normal_register_is_readonly_and_new_button_starts_a_clean_create_session()
    {
        var api = new SalesOrderInteractionTests.FakeSalesApi { CreateOrderNumberFactory = n => $"05268000{n}" };
        var notifier = new SalesChangeNotifier();
        var notifications = 0;
        notifier.Changed += () => notifications++;
        await using var ctx = Context(api, notifier);
        var cut = ctx.Render<SalesOrderWindow>();
        await FillMinimalAsync(cut, api);
        cut.Find("[data-register]").Click();
        cut.WaitForAssertion(() => Assert.Equal(1, api.CreateAttempts));
        cut.WaitForAssertion(() => Assert.Contains("اطلاعات ثبت‌شده", cut.Find(".mud-alert").TextContent));
        Assert.True(cut.Find("input[data-quantity]").HasAttribute("disabled"));
        Assert.Equal("۰۵۲۶۸۰۰۰۱", NumberFieldValue(cut));
        Assert.NotNull(cut.Find("footer [data-new]"));
        Assert.False(cut.Find("footer [data-new]").HasAttribute("disabled"));
        Assert.Equal(1, notifications);

        cut.Find("footer [data-new]").Click();
        cut.WaitForAssertion(() => Assert.False(cut.Find("input[data-quantity]").HasAttribute("disabled")));
        await AssertBlankCreateFormAsync(cut);
        await FillMinimalAsync(cut, api);
        cut.Find("[data-register]").Click();
        cut.WaitForAssertion(() => Assert.Equal(2, api.CreateAttempts));
        cut.WaitForAssertion(() => Assert.Contains("۰۵۲۶۸۰۰۰۲", cut.Markup));
        Assert.Null(api.Updated);
        Assert.True(cut.Find("input[data-quantity]").HasAttribute("disabled"));
        Assert.Equal(2, notifications);
    }

    [Fact]
    public async Task Readonly_existing_order_and_copy_new_switch_to_real_create_mode_even_with_initial_parameters()
    {
        var original = new SalesOrderResponse(67891, "052680001", 20001, new DateOnly(2026, 12, 13), 1, 1, null, "یادداشت",
            [new SalesOrderItemResponse(11, 410001, 5, 2, "قلم", "05268000101", new DateOnly(2026, 5, 6), true)], 997);
        var api = new SalesOrderInteractionTests.FakeSalesApi { Existing = original, CreateOrderNumberFactory = n => $"05268000{n}" };
        await using var ctx = Context(api);
        var readOnly = ctx.Render<SalesOrderWindow>(p => p.Add(x => x.OrderId, 67891));
        readOnly.WaitForAssertion(() => Assert.True(readOnly.Find("input[data-quantity]").HasAttribute("disabled")));
        Assert.True(readOnly.Find("[data-register]").HasAttribute("disabled"));
        readOnly.Find("[data-new]").Click();
        readOnly.WaitForAssertion(() => Assert.False(readOnly.Find("input[data-quantity]").HasAttribute("disabled")));
        await AssertBlankCreateFormAsync(readOnly);
        await FillMinimalAsync(readOnly, api);
        readOnly.Find("[data-register]").Click();
        readOnly.WaitForAssertion(() => Assert.Equal(1, api.CreateAttempts));
        Assert.Null(api.Updated);
        Assert.Equal("", api.CreateRequests[0].OrderNumber);
        readOnly.WaitForAssertion(() => Assert.True(readOnly.Find("input[data-quantity]").HasAttribute("disabled")));

        api.Existing = original;
        var copy = ctx.Render<SalesOrderWindow>(p => p.Add(x => x.OrderId, 67891).Add(x => x.CopyAsNew, true));
        copy.WaitForAssertion(() => Assert.Equal(new DateTime(2026, 5, 6), DeliveryDatePickers(copy)[0].Instance.Value));
        Assert.NotNull(copy.Find("[data-register-new]"));
        copy.Find("[data-register]").Click();
        copy.WaitForAssertion(() => Assert.Equal(2, api.CreateAttempts));
        copy.WaitForAssertion(() => Assert.True(copy.Find("input[data-quantity]").HasAttribute("disabled")));
        copy.Find("[data-new]").Click();
        copy.WaitForAssertion(() => Assert.False(copy.Find("input[data-quantity]").HasAttribute("disabled")));
        await AssertBlankCreateFormAsync(copy);
        await FillMinimalAsync(copy, api);
        copy.Find("[data-register-new]").Click();
        copy.WaitForAssertion(() => Assert.Equal(3, api.CreateAttempts));
        Assert.Equal("", api.CreateRequests[2].OrderNumber);
        Assert.Single(copy.FindAll("tbody tr"));
        Assert.Null(api.Updated);
    }

    [Fact]
    public async Task Inline_existing_order_new_uses_parent_path_keeps_stable_instance_and_saves_new_order()
    {
        var original = new SalesOrderResponse(67891, "052680001", 20001, new DateOnly(2026, 12, 13), 1, 1, null, null,
            [new SalesOrderItemResponse(11, 410001, 5, 2, null, "05268000101")], 997);
        var api = new SalesOrderInteractionTests.FakeSalesApi { Existing = original, CreateOrderNumberFactory = n => $"05268000{n}" };
        await using var ctx = Context(api);
        var cut = ctx.Render<SalesOrderListWindow>();
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("tbody tr")));
        var grid = cut.FindComponent<MudDataGrid<SalesOrderListRow>>();
        await cut.InvokeAsync(() => grid.Instance.RowClick.InvokeAsync(new DataGridRowClickEventArgs<SalesOrderListRow>(new(), new(67891, "052680001", 20001, "مشتری آزمایشی", 997, new(2026, 12, 13), 1, 5), 0)));
        cut.WaitForAssertion(() => Assert.Equal(67891, cut.FindComponent<SalesOrderWindow>().Instance.OrderId));
        var instance = cut.FindComponent<SalesOrderWindow>().Instance;
        cut.WaitForAssertion(() => Assert.True(cut.Find("[data-testid='sales-order-window'] input[data-quantity]").HasAttribute("disabled")));

        cut.Find("[data-testid='sales-order-window'] [data-new]").Click();
        cut.WaitForAssertion(() => Assert.False(cut.Find("[data-testid='sales-order-window'] input[data-quantity]").HasAttribute("disabled")));
        cut.WaitForAssertion(() => Assert.Null(cut.FindComponent<SalesOrderWindow>().Instance.OrderId));
        var afterNew = cut.FindComponent<SalesOrderWindow>().Instance;
        Assert.Same(instance, afterNew);
        await FillMinimalAsync(cut.FindComponent<SalesOrderWindow>(), api);
        cut.Find("[data-testid='sales-order-window'] [data-register]").Click();
        cut.WaitForAssertion(() => Assert.Equal(1, api.CreateAttempts));
        Assert.Null(api.Updated);
        Assert.Equal("", api.CreateRequests[0].OrderNumber);
        Assert.NotNull(cut.Find("[data-testid='sales-order-window']"));
    }

    [Fact]
    public async Task Edit_update_stays_readonly_and_new_starts_create_without_auto_creating()
    {
        var original = new SalesOrderResponse(67891, "052680001", 20001, new DateOnly(2026, 12, 13), 1, 1, null, null,
            [new SalesOrderItemResponse(11, 410001, 5, 2, null, "05268000101", new DateOnly(2026, 4, 5), true)], 997);
        var api = new SalesOrderInteractionTests.FakeSalesApi { Existing = original, CreateOrderNumberFactory = n => $"05268000{n}" };
        await using var ctx = Context(api);
        var cut = ctx.Render<SalesOrderWindow>(p => p.Add(x => x.OrderId, 67891).Add(x => x.StartEditable, true));
        cut.WaitForAssertion(() => Assert.False(cut.Find("input[data-quantity]").HasAttribute("disabled")));
        cut.Find("input[data-quantity]").Input("۷");
        cut.Find("[data-register]").Click();
        cut.WaitForAssertion(() => Assert.Equal(1, api.UpdateAttempts));
        cut.WaitForAssertion(() => Assert.Contains("به‌روزرسانی شد", cut.Find(".mud-alert").TextContent));
        Assert.True(cut.Find("input[data-quantity]").HasAttribute("disabled"));
        Assert.Null(api.Created);
        Assert.NotNull(cut.Find("[data-new]"));

        cut.Find("[data-new]").Click();
        cut.WaitForAssertion(() => Assert.False(cut.Find("input[data-quantity]").HasAttribute("disabled")));
        await AssertBlankCreateFormAsync(cut);
        await FillMinimalAsync(cut, api);
        cut.Find("[data-register]").Click();
        cut.WaitForAssertion(() => Assert.Equal(1, api.CreateAttempts));
        Assert.Equal(1, api.UpdateAttempts);
        Assert.Equal("", api.CreateRequests[0].OrderNumber);
        cut.WaitForAssertion(() => Assert.True(cut.Find("input[data-quantity]").HasAttribute("disabled")));
    }

    [Fact]
    public async Task Failed_register_and_new_keeps_dirty_and_values_and_new_cancel_guard_does_not_clear_dirty()
    {
        var api = new SalesOrderInteractionTests.FakeSalesApi();
        await using var ctx = Context(api);
        var cut = ctx.Render<SalesOrderWindow>();
        await FillMinimalAsync(cut, api);
        api.CreateError = new InvalidOperationException("network down");
        cut.Find("[data-register-new]").Click();
        cut.WaitForAssertion(() => Assert.Contains("انجام درخواست ناموفق", cut.Find(".mud-alert").TextContent));
        Assert.Equal(1, api.CreateAttempts);
        Assert.NotNull(cut.Find("[data-dirty-dot]"));
        Assert.Single(cut.FindAll("tbody tr"));
        Assert.NotNull(cut.FindComponents<MudAutocomplete<SalesLookup>>()[0].Instance.GetState(x => x.Value));
        Assert.Equal("", NumberFieldValue(cut));

        api.CreateError = null;
        Assert.Empty(cut.FindAll("[data-new]"));
        cut.Find("[data-cancel]").Click();
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("[data-close-confirm]")));
        cut.Find("[data-close-confirm-cancel]").Click();
        Assert.NotNull(cut.Find("[data-dirty-dot]"));
        Assert.NotNull(cut.FindComponents<MudAutocomplete<SalesLookup>>()[0].Instance.GetState(x => x.Value));
        Assert.Single(cut.FindAll("tbody tr"));

        cut.Find("[data-cancel]").Click();
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("[data-close-confirm]")));
        cut.Find("[data-close-confirm-ok]").Click();
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll("tbody tr")));
        await AssertBlankCreateFormAsync(cut);
        Assert.Equal(1, api.CreateAttempts);
    }

    [Fact]
    public async Task New_button_on_readonly_pending_form_requires_guard_and_cancel_keeps_dirty()
    {
        var api = new SalesOrderInteractionTests.FakeSalesApi();
        var notifier = new SalesChangeNotifier();
        var notifications = 0;
        notifier.Changed += () => notifications++;
        await using var ctx = Context(api, notifier);
        var cut = ctx.Render<SalesOrderWindow>();
        await FillMinimalAsync(cut, api);
        api.OrderReadError = new InvalidOperationException("readback failed");
        cut.Find("[data-register]").Click();
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("[data-readback-pending]")));
        Assert.NotNull(cut.Find("[data-dirty-dot]"));
        Assert.False(cut.Find("[data-new]").HasAttribute("disabled"));

        cut.Find("[data-new]").Click();
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("[data-close-confirm]")));
        cut.Find("[data-close-confirm-cancel]").Click();
        Assert.NotNull(cut.Find("[data-readback-pending]"));
        Assert.NotNull(cut.Find("[data-dirty-dot]"));
        Assert.NotNull(cut.FindComponents<MudAutocomplete<SalesLookup>>()[0].Instance.GetState(x => x.Value));

        cut.Find("[data-new]").Click();
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("[data-close-confirm]")));
        cut.Find("[data-close-confirm-ok]").Click();
        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll("[data-readback-pending]")));
        await AssertBlankCreateFormAsync(cut);
        Assert.Equal(1, api.CreateAttempts);
        Assert.Equal(1, notifications);
    }

    [Fact]
    public async Task Post_success_with_readback_failure_never_resubmits_and_retry_readback_then_resets_for_new()
    {
        var api = new SalesOrderInteractionTests.FakeSalesApi { CreateOrderNumberFactory = n => $"05268000{n}" };
        var notifier = new SalesChangeNotifier();
        var notifications = 0;
        notifier.Changed += () => notifications++;
        await using var ctx = Context(api, notifier);
        var cut = ctx.Render<SalesOrderWindow>();
        await FillMinimalAsync(cut, api);
        api.OrderReadError = new InvalidOperationException("readback failed");
        cut.Find("[data-register-new]").Click();
        cut.WaitForAssertion(() => Assert.Equal(1, api.CreateAttempts));
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("[data-readback-pending]")));
        Assert.Contains("انجام درخواست ناموفق", cut.Find(".mud-alert").TextContent);
        Assert.Contains("۰۵۲۶۸۰۰۰۱", cut.Find("[data-readback-pending]").TextContent);
        Assert.NotNull(cut.Find("[data-retry-readback]"));
        Assert.True(cut.Find("[data-register]").HasAttribute("disabled"));
        Assert.Empty(cut.FindAll("[data-register-new]"));
        Assert.NotNull(cut.Find("[data-new]"));
        Assert.NotNull(cut.Find("[data-dirty-dot]"));
        Assert.NotNull(cut.FindComponents<MudAutocomplete<SalesLookup>>()[0].Instance.GetState(x => x.Value));
        Assert.Equal(1, notifications);

        // Disabled resubmit controls must not produce another POST.
        api.OrderReadError = null;
        cut.Find("[data-retry-readback]").Click();
        cut.WaitForAssertion(() => Assert.Equal(1, api.CreateAttempts));
        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll("[data-readback-pending]")));
        cut.WaitForAssertion(() => Assert.Contains("۰۵۲۶۸۰۰۰۱", cut.Markup));
        Assert.Equal("", NumberFieldValue(cut));
        await AssertBlankCreateFormAsync(cut);
        Assert.Equal(1, notifications);
        Assert.Equal(1, api.CreateAttempts);

        await FillMinimalAsync(cut, api);
        cut.Find("[data-register-new]").Click();
        cut.WaitForAssertion(() => Assert.Equal(2, api.CreateAttempts));
        Assert.Equal("", api.CreateRequests[1].OrderNumber);
        Assert.Equal(2, notifications);
    }

    [Fact]
    public async Task Normal_register_readback_failure_retries_to_readonly_document_without_reset_or_resubmit()
    {
        var api = new SalesOrderInteractionTests.FakeSalesApi();
        await using var ctx = Context(api);
        var cut = ctx.Render<SalesOrderWindow>();
        await FillMinimalAsync(cut, api);
        api.OrderReadError = new InvalidOperationException("readback failed");
        cut.Find("[data-register]").Click();
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("[data-readback-pending]")));
        Assert.Equal(1, api.CreateAttempts);
        Assert.NotNull(cut.Find("[data-dirty-dot]"));
        api.OrderReadError = null;
        cut.Find("[data-retry-readback]").Click();
        cut.WaitForAssertion(() => Assert.Contains("اطلاعات ثبت‌شده", cut.Find(".mud-alert").TextContent));
        Assert.True(cut.Find("input[data-quantity]").HasAttribute("disabled"));
        Assert.Equal("۰۵۲۶۸۰۰۰۱", NumberFieldValue(cut));
        Assert.Equal(1, api.CreateAttempts);
        Assert.NotNull(cut.Find("[data-new]"));
    }

    [Fact]
    public async Task Busy_guard_prevents_double_post_and_ctrl_s_keeps_normal_register_and_update_behavior()
    {
        var api = new SalesOrderInteractionTests.FakeSalesApi { CreateGate = new TaskCompletionSource<bool>() };
        await using var ctx = Context(api);
        var cut = ctx.Render<SalesOrderWindow>();
        await FillMinimalAsync(cut, api);
        await cut.InvokeAsync(() => cut.Find("[data-register-new]").Click());
        await cut.InvokeAsync(() => cut.Find("[data-register-new]").Click());
        await cut.InvokeAsync(() => cut.Find("[data-register]").Click());
        Assert.Equal(1, api.CreateAttempts);
        api.CreateGate.SetResult(true);
        cut.WaitForAssertion(() => Assert.Contains("۰۵۲۶۸۰۰۰۱", cut.Markup));
        Assert.Equal(1, api.CreateAttempts);

        api.CreateGate = null;
        await FillMinimalAsync(cut, api);
        await cut.InvokeAsync(() => cut.FindComponent<ErpWindowContent>().Instance.OnShortcut("save"));
        cut.WaitForAssertion(() => Assert.Equal(2, api.CreateAttempts));
        cut.WaitForAssertion(() => Assert.True(cut.Find("input[data-quantity]").HasAttribute("disabled")));
        Assert.Equal("۰۵۲۶۸۰۰۰۱", NumberFieldValue(cut));

        var original = new SalesOrderResponse(67891, "052680001", 20001, new DateOnly(2026, 12, 13), 1, 1, null, null,
            [new SalesOrderItemResponse(11, 410001, 5, 2, null, "05268000101")], 997);
        api.Existing = original;
        var edit = ctx.Render<SalesOrderWindow>(p => p.Add(x => x.OrderId, 67891).Add(x => x.StartEditable, true));
        edit.WaitForAssertion(() => Assert.False(edit.Find("input[data-quantity]").HasAttribute("disabled")));
        edit.Find("input[data-quantity]").Input("۶");
        await edit.InvokeAsync(() => edit.FindComponent<ErpWindowContent>().Instance.OnShortcut("save"));
        edit.WaitForAssertion(() => Assert.Equal(1, api.UpdateAttempts));
        edit.WaitForAssertion(() => Assert.True(edit.Find("input[data-quantity]").HasAttribute("disabled")));
        Assert.Equal(2, api.CreateAttempts);
        Assert.Contains("به‌روزرسانی شد", edit.Find(".mud-alert").TextContent);
    }
}
