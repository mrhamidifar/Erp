using Bunit;
using Erp.Contracts.Sales;
using Erp.UI.Shared.Components;
using Erp.UI.Shared.Forms;
using Erp.UI.Shared.Sales;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Extensions;
using MudBlazor.Services;

namespace Erp.UI.Shared.Tests;

public sealed class SalesOrderItemFieldsTests
{
    private static BunitContext Context(SalesOrderInteractionTests.FakeSalesApi api)
    {
        var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddMudServices();
        ctx.Services.AddSingleton<ISalesApi>(api);
        return ctx;
    }

    private static List<IRenderedComponent<MudCheckBox<bool>>> PriorityBoxes(IRenderedComponent<SalesOrderWindow> cut) =>
        cut.FindComponents<MudCheckBox<bool>>().ToList();

    private static List<IRenderedComponent<ErpDatePicker>> ShipDatePickers(IRenderedComponent<SalesOrderWindow> cut) =>
        cut.FindComponents<ErpDatePicker>().Where(x => x.Instance.Label == "تاریخ تحویل").ToList();

    private static async Task SelectCustomerTypeGroupAsync(IRenderedComponent<SalesOrderWindow> cut, SalesOrderInteractionTests.FakeSalesApi api, bool withProduct = true)
    {
        var customer = cut.FindComponents<MudAutocomplete<SalesLookup>>()[0];
        await cut.InvokeAsync(() => customer.Instance.ValueChanged.InvokeAsync(new SalesLookup(20001, "مشتری آزمایشی", "C-01")));
        var salesType = cut.FindComponents<MudSelect<int?>>().Single(x => x.Instance.Label == "نوع فروش");
        await cut.InvokeAsync(() => salesType.Instance.ValueChanged.InvokeAsync((int?)1));
        var group = cut.FindComponents<MudSelect<long?>>().Single();
        await cut.InvokeAsync(() => group.Instance.ValueChanged.InvokeAsync((long?)997));
        if (withProduct)
        {
            var product = cut.FindComponents<MudAutocomplete<SalesProductLookup>>()[0];
            await cut.InvokeAsync(() => product.Instance.ValueChanged.InvokeAsync(api.Products[0]));
            cut.Find("input[data-quantity]").Input("۲٫۵");
        }
    }

    [Fact]
    public async Task Row_fields_render_with_exact_labels_and_start_null_false_per_row()
    {
        var api = new SalesOrderInteractionTests.FakeSalesApi();
        await using var ctx = Context(api);
        var cut = ctx.Render<SalesOrderWindow>();
        Assert.Contains("تاریخ تحویل", cut.Find("thead").TextContent);
        Assert.DoesNotContain("ارسال ترجیحی تا", cut.Markup);
        Assert.Equal("تاریخ تحویل", cut.Find("td.col-ship-date").GetAttribute("data-label"));
        Assert.Contains("اولویت‌دار", cut.Find("thead").TextContent);
        Assert.Single(PriorityBoxes(cut));
        Assert.False(PriorityBoxes(cut)[0].Instance.GetState(x => x.Value));
        Assert.Null(Assert.Single(ShipDatePickers(cut)).Instance.Value);

        cut.Find("[data-add-row]").Click();
        Assert.Equal(2, PriorityBoxes(cut).Count);
        Assert.Equal(2, ShipDatePickers(cut).Count);
        Assert.All(PriorityBoxes(cut), x => Assert.False(x.Instance.GetState(x => x.Value)));
        Assert.All(ShipDatePickers(cut), x => Assert.Null(x.Instance.Value));

        await cut.InvokeAsync(() => ShipDatePickers(cut)[0].Instance.ValueChanged.InvokeAsync(new DateTime(2026, 1, 5)));
        await cut.InvokeAsync(() => PriorityBoxes(cut)[0].Instance.ValueChanged.InvokeAsync(true));
        Assert.Equal(new DateTime(2026, 1, 5), ShipDatePickers(cut)[0].Instance.Value);
        Assert.True(PriorityBoxes(cut)[0].Instance.GetState(x => x.Value));
        Assert.False(PriorityBoxes(cut)[1].Instance.GetState(x => x.Value));
        Assert.Null(ShipDatePickers(cut)[1].Instance.Value);

        await cut.InvokeAsync(() => ShipDatePickers(cut)[1].Instance.ValueChanged.InvokeAsync(new DateTime(2026, 2, 6)));
        await cut.InvokeAsync(() => ShipDatePickers(cut)[0].Instance.ValueChanged.InvokeAsync(null));
        await cut.InvokeAsync(() => PriorityBoxes(cut)[0].Instance.ValueChanged.InvokeAsync(false));
        Assert.Null(ShipDatePickers(cut)[0].Instance.Value);
        Assert.False(PriorityBoxes(cut)[0].Instance.GetState(x => x.Value));
        Assert.Equal(new DateTime(2026, 2, 6), ShipDatePickers(cut)[1].Instance.Value);
        Assert.False(PriorityBoxes(cut)[1].Instance.GetState(x => x.Value));

        await cut.InvokeAsync(() => PriorityBoxes(cut)[1].Instance.ValueChanged.InvokeAsync(true));
        Assert.True(PriorityBoxes(cut)[1].Instance.GetState(x => x.Value));
        Assert.False(PriorityBoxes(cut)[0].Instance.GetState(x => x.Value));
        Assert.Null(ShipDatePickers(cut)[0].Instance.Value);
    }

    [Fact]
    public async Task Group_change_add_remove_preserve_row_fields_and_new_rows_default_null_false()
    {
        var api = new SalesOrderInteractionTests.FakeSalesApi();
        await using var ctx = Context(api);
        var cut = ctx.Render<SalesOrderWindow>();
        await SelectCustomerTypeGroupAsync(cut, api, withProduct: false);
        cut.Find("[data-add-row]").Click();
        await cut.InvokeAsync(() => cut.FindComponents<MudAutocomplete<SalesProductLookup>>()[0].Instance.ValueChanged.InvokeAsync(api.Products[0]));
        await cut.InvokeAsync(() => cut.FindComponents<MudAutocomplete<SalesProductLookup>>()[1].Instance.ValueChanged.InvokeAsync(api.Products[1]));
        await cut.InvokeAsync(() => ShipDatePickers(cut)[0].Instance.ValueChanged.InvokeAsync(new DateTime(2026, 1, 5)));
        await cut.InvokeAsync(() => PriorityBoxes(cut)[0].Instance.ValueChanged.InvokeAsync(true));
        await cut.InvokeAsync(() => ShipDatePickers(cut)[1].Instance.ValueChanged.InvokeAsync(new DateTime(2026, 2, 6)));

        var group = cut.FindComponents<MudSelect<long?>>().Single();
        await cut.InvokeAsync(() => group.Instance.ValueChanged.InvokeAsync((long?)998));
        cut.WaitForAssertion(() => Assert.Contains("کالاهای انتخاب‌شده", cut.Find("[data-products-cleared]").TextContent));
        Assert.Equal(new DateTime(2026, 1, 5), ShipDatePickers(cut)[0].Instance.Value);
        Assert.True(PriorityBoxes(cut)[0].Instance.GetState(x => x.Value));
        Assert.Equal(new DateTime(2026, 2, 6), ShipDatePickers(cut)[1].Instance.Value);
        Assert.False(PriorityBoxes(cut)[1].Instance.GetState(x => x.Value));

        cut.Find("[data-add-row]").Click();
        Assert.Equal(3, PriorityBoxes(cut).Count);
        Assert.False(PriorityBoxes(cut)[2].Instance.GetState(x => x.Value));
        Assert.Null(ShipDatePickers(cut)[2].Instance.Value);
        cut.FindAll("[data-remove-row]")[0].Click();
        Assert.Equal(2, PriorityBoxes(cut).Count);
        Assert.Equal(new DateTime(2026, 2, 6), ShipDatePickers(cut)[0].Instance.Value);
        Assert.False(PriorityBoxes(cut)[0].Instance.GetState(x => x.Value));
        Assert.Null(ShipDatePickers(cut)[1].Instance.Value);
        Assert.False(PriorityBoxes(cut)[1].Instance.GetState(x => x.Value));
    }

    [Fact]
    public async Task Create_sends_per_row_fields_and_readback_is_readonly_and_cancel_resets_to_null_false()
    {
        var api = new SalesOrderInteractionTests.FakeSalesApi();
        await using var ctx = Context(api);
        var cut = ctx.Render<SalesOrderWindow>();
        await SelectCustomerTypeGroupAsync(cut, api, withProduct: false);
        cut.Find("[data-add-row]").Click();
        for (var i = 0; i < 2; i++)
        {
            var index = i;
            await cut.InvokeAsync(() => cut.FindComponents<MudAutocomplete<SalesProductLookup>>()[index].Instance.ValueChanged.InvokeAsync(api.Products[index]));
            cut.FindAll("input[data-quantity]")[index].Input(index == 0 ? "۲٫۵" : "۳");
        }
        await cut.InvokeAsync(() => ShipDatePickers(cut)[0].Instance.ValueChanged.InvokeAsync(new DateTime(2026, 4, 5)));
        await cut.InvokeAsync(() => PriorityBoxes(cut)[0].Instance.ValueChanged.InvokeAsync(true));
        Assert.False(PriorityBoxes(cut)[1].Instance.GetState(x => x.Value));
        Assert.Null(ShipDatePickers(cut)[1].Instance.Value);

        cut.Find("[data-register]").Click();
        cut.WaitForAssertion(() => Assert.NotNull(api.Created));
        Assert.Equal(new DateOnly(2026, 4, 5), api.Created!.Items[0].SalesRequestedShipByDate);
        Assert.True(api.Created.Items[0].IsPriority);
        Assert.Null(api.Created.Items[1].SalesRequestedShipByDate);
        Assert.False(api.Created.Items[1].IsPriority);

        cut.WaitForAssertion(() => Assert.Contains("اطلاعات ثبت‌شده", cut.Find(".mud-alert").TextContent));
        Assert.All(PriorityBoxes(cut), x => Assert.True(x.Instance.Disabled));
        Assert.All(ShipDatePickers(cut), x => Assert.True(x.Instance.Disabled));
        Assert.True(PriorityBoxes(cut)[0].Instance.GetState(x => x.Value));
        Assert.False(PriorityBoxes(cut)[1].Instance.GetState(x => x.Value));
        Assert.Equal(new DateTime(2026, 4, 5), ShipDatePickers(cut)[0].Instance.Value);
        Assert.Null(ShipDatePickers(cut)[1].Instance.Value);

        cut.Find("[data-cancel]").Click();
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll("tbody tr")));
        Assert.False(PriorityBoxes(cut)[0].Instance.GetState(x => x.Value));
        Assert.Null(ShipDatePickers(cut)[0].Instance.Value);
        Assert.Empty(cut.FindAll("[data-dirty-dot]"));
    }

    [Fact]
    public async Task Copy_as_new_preserves_fields_and_legacy_readback_defaults_null_false()
    {
        var api = new SalesOrderInteractionTests.FakeSalesApi
        {
            Existing = new SalesOrderResponse(67891, "052680001", 20001, new DateOnly(2026, 12, 13), 1, 1, null, "یادداشت",
                [
                    new SalesOrderItemResponse(11, 410001, 5, 2, "قلم", "05268000101", new DateOnly(2026, 5, 6), true),
                    new SalesOrderItemResponse(12, 410002, 3, 2, null, "05268000102")
                ], 997)
        };
        await using var ctx = Context(api);
        var cut = ctx.Render<SalesOrderWindow>(p => p.Add(x => x.OrderId, 67891).Add(x => x.CopyAsNew, true));
        cut.WaitForAssertion(() => Assert.Equal(2, ShipDatePickers(cut).Count));
        Assert.True(PriorityBoxes(cut)[0].Instance.GetState(x => x.Value));
        Assert.Equal(new DateTime(2026, 5, 6), ShipDatePickers(cut)[0].Instance.Value);
        Assert.False(PriorityBoxes(cut)[1].Instance.GetState(x => x.Value));
        Assert.Null(ShipDatePickers(cut)[1].Instance.Value);
        Assert.DoesNotContain("شماره قلم", cut.Find("thead").TextContent);

        cut.Find("[data-register]").Click();
        cut.WaitForAssertion(() => Assert.NotNull(api.Created));
        Assert.Equal(new DateOnly(2026, 5, 6), api.Created!.Items[0].SalesRequestedShipByDate);
        Assert.True(api.Created.Items[0].IsPriority);
        Assert.Null(api.Created.Items[1].SalesRequestedShipByDate);
        Assert.False(api.Created.Items[1].IsPriority);

        // A legacy item omitted the new JSON fields; readback must show defaults, not crash.
        api.Existing = new SalesOrderResponse(67892, "052680002", 20001, new DateOnly(2026, 12, 14), 1, 1, null, null,
            [new SalesOrderItemResponse(20, 410001, 2, 2, null, "05268000201")], 997);
        var legacy = ctx.Render<SalesOrderWindow>(p => p.Add(x => x.OrderId, 67892));
        legacy.WaitForAssertion(() => Assert.Single(legacy.FindAll("tbody tr")));
        Assert.False(PriorityBoxes(legacy)[0].Instance.GetState(x => x.Value));
        Assert.Null(ShipDatePickers(legacy)[0].Instance.Value);
        Assert.True(PriorityBoxes(legacy)[0].Instance.Disabled);
        Assert.True(ShipDatePickers(legacy)[0].Instance.Disabled);
    }

    [Fact]
    public async Task Edit_mode_adjusts_clears_and_cancel_reverts_fields_and_failed_save_keeps_dirty()
    {
        var original = new SalesOrderResponse(67891, "052680001", 20001, new DateOnly(2026, 12, 13), 1, 1, null, null,
            [
                new SalesOrderItemResponse(11, 410001, 5, 2, null, "05268000101", new DateOnly(2026, 4, 5), true),
                new SalesOrderItemResponse(12, 410002, 3, 2, null, "05268000102")
            ], 997);
        var api = new SalesOrderInteractionTests.FakeSalesApi { Existing = original };
        await using var ctx = Context(api);
        var cut = ctx.Render<SalesOrderWindow>(p => p.Add(x => x.OrderId, 67891).Add(x => x.StartEditable, true));
        cut.WaitForAssertion(() => Assert.False(PriorityBoxes(cut)[0].Instance.Disabled));
        Assert.True(PriorityBoxes(cut)[0].Instance.GetState(x => x.Value));
        Assert.Equal(new DateTime(2026, 4, 5), ShipDatePickers(cut)[0].Instance.Value);

        await cut.InvokeAsync(() => PriorityBoxes(cut)[0].Instance.ValueChanged.InvokeAsync(false));
        await cut.InvokeAsync(() => ShipDatePickers(cut)[0].Instance.ValueChanged.InvokeAsync(null));
        await cut.InvokeAsync(() => PriorityBoxes(cut)[1].Instance.ValueChanged.InvokeAsync(true));
        await cut.InvokeAsync(() => ShipDatePickers(cut)[1].Instance.ValueChanged.InvokeAsync(new DateTime(2026, 8, 9)));
        Assert.NotNull(cut.Find("[data-dirty-dot]"));
        cut.Find("[data-cancel]").Click();
        cut.WaitForAssertion(() => Assert.All(PriorityBoxes(cut), x => Assert.True(x.Instance.Disabled)));
        Assert.True(PriorityBoxes(cut)[0].Instance.GetState(x => x.Value));
        Assert.Equal(new DateTime(2026, 4, 5), ShipDatePickers(cut)[0].Instance.Value);
        Assert.False(PriorityBoxes(cut)[1].Instance.GetState(x => x.Value));
        Assert.Null(ShipDatePickers(cut)[1].Instance.Value);
        Assert.Empty(cut.FindAll("[data-dirty-dot]"));

        // Re-open in edit mode and prove failed save keeps values/dirty while successful save sends cleared and set fields.
        api.Existing = original;
        await using var ctx2 = Context(api);
        var edit = ctx2.Render<SalesOrderWindow>(p => p.Add(x => x.OrderId, 67891).Add(x => x.StartEditable, true));
        edit.WaitForAssertion(() => Assert.False(PriorityBoxes(edit)[0].Instance.Disabled));
        await edit.InvokeAsync(() => PriorityBoxes(edit)[0].Instance.ValueChanged.InvokeAsync(false));
        await edit.InvokeAsync(() => ShipDatePickers(edit)[0].Instance.ValueChanged.InvokeAsync(null));
        await edit.InvokeAsync(() => PriorityBoxes(edit)[1].Instance.ValueChanged.InvokeAsync(true));
        await edit.InvokeAsync(() => ShipDatePickers(edit)[1].Instance.ValueChanged.InvokeAsync(new DateTime(2026, 8, 9)));
        api.UpdateError = new InvalidOperationException("update failed");
        edit.Find("[data-register]").Click();
        edit.WaitForAssertion(() => Assert.Contains("انجام درخواست ناموفق", edit.Find(".mud-alert").TextContent));
        Assert.False(PriorityBoxes(edit)[0].Instance.GetState(x => x.Value));
        Assert.Null(ShipDatePickers(edit)[0].Instance.Value);
        Assert.True(PriorityBoxes(edit)[1].Instance.GetState(x => x.Value));
        Assert.Equal(new DateTime(2026, 8, 9), ShipDatePickers(edit)[1].Instance.Value);
        Assert.NotNull(edit.Find("[data-dirty-dot]"));
        Assert.False(PriorityBoxes(edit)[0].Instance.Disabled);

        api.UpdateError = null;
        edit.Find("[data-register]").Click();
        edit.WaitForAssertion(() => Assert.NotNull(api.Updated));
        Assert.False(api.Updated!.Items[0].IsPriority);
        Assert.Null(api.Updated.Items[0].SalesRequestedShipByDate);
        Assert.True(api.Updated.Items[1].IsPriority);
        Assert.Equal(new DateOnly(2026, 8, 9), api.Updated.Items[1].SalesRequestedShipByDate);
        edit.WaitForAssertion(() => Assert.Contains("به‌روزرسانی شد", edit.Find(".mud-alert").TextContent));
        Assert.True(PriorityBoxes(edit)[0].Instance.Disabled);
        Assert.False(PriorityBoxes(edit)[0].Instance.GetState(x => x.Value));
        Assert.True(PriorityBoxes(edit)[1].Instance.GetState(x => x.Value));
        Assert.Equal(new DateTime(2026, 8, 9), ShipDatePickers(edit)[1].Instance.Value);
    }

    [Fact]
    public async Task Pdf_item_table_contains_ship_date_and_priority_columns()
    {
        var api = new SalesOrderInteractionTests.FakeSalesApi();
        await using var ctx = Context(api);
        var cut = ctx.Render<SalesOrderWindow>();
        await SelectCustomerTypeGroupAsync(cut, api);
        await cut.InvokeAsync(() => ShipDatePickers(cut)[0].Instance.ValueChanged.InvokeAsync(new DateTime(2026, 1, 2)));
        await cut.InvokeAsync(() => PriorityBoxes(cut)[0].Instance.ValueChanged.InvokeAsync(true));
        var table = Assert.Single(cut.FindComponent<ErpCrudPage>().Instance.PdfDocument!.Tables!);
        Assert.Equal(["ردیف", "کالا", "مقدار", "واحد", "یادداشت قلم", "تاریخ تحویل", "اولویت‌دار"], table.Headers);
        var row = Assert.Single(table.Rows);
        Assert.Equal("بله", row[6]);
        Assert.NotEqual("—", row[5]);
        Assert.Contains("/", row[5]);
    }
}
