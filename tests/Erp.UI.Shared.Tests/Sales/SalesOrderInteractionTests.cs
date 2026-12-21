using Bunit;
using Erp.Contracts.Sales;
using Erp.UI.Shared.Components;
using Erp.UI.Shared.Desktop.State;
using Erp.UI.Shared.Sales;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Extensions;
using MudBlazor.Services;

namespace Erp.UI.Shared.Tests;

public sealed class SalesOrderInteractionTests
{
    private static BunitContext Context(FakeSalesApi api)
    {
        var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddMudServices();
        ctx.Services.AddSingleton<ISalesApi>(api);
        return ctx;
    }

    [Fact]
    public async Task Blank_rows_are_editable_and_Persian_quantities_update_total_and_remove()
    {
        var api = new FakeSalesApi();
        await using var ctx = Context(api);
        var cut = ctx.Render<SalesOrderWindow>();
        Assert.Single(cut.FindAll("tbody tr"));
        Assert.Contains("/api/sales/customers?state=2", api.Paths);
        Assert.True(cut.FindComponents<MudAutocomplete<SalesProductLookup>>().Last().Instance.Disabled);
        cut.Find("[data-add-row]").Click();
        Assert.Equal(2, cut.FindAll("tbody tr").Count);
        cut.FindAll("input[data-quantity]")[0].Input("۱۲٫۵");
        cut.FindAll("input[data-quantity]")[1].Input("٢٫٢٥");
        Assert.Contains("۱۴٫۷۵", cut.Find("[data-total]").TextContent);
        cut.FindAll("[data-remove-row]")[0].Click();
        Assert.Single(cut.FindAll("tbody tr"));
        Assert.Contains("۲٫۲۵", cut.Find("[data-total]").TextContent);
        Assert.NotNull(cut.Find("footer [data-register]"));
        Assert.NotNull(cut.Find("footer [data-cancel]"));
        Assert.DoesNotContain("997", cut.Find("tbody").TextContent);
        Assert.DoesNotContain("410", cut.Find("tbody").TextContent);
    }

    [Fact]
    public async Task Products_use_real_group_id_and_search_all_matches_by_code_or_full_name()
    {
        var api = new FakeSalesApi();
        await using var ctx = Context(api);
        var provider = ctx.Render<MudPopoverProvider>();
        var cut = ctx.Render<SalesOrderWindow>();
        var group = cut.FindComponents<MudSelect<long?>>().Single();
        await cut.InvokeAsync(() => group.Instance.ValueChanged.InvokeAsync((long?)997));
        Assert.Contains("/api/sales/product-groups/997/products?groupingId=576", api.Paths);
        var product = cut.FindComponents<MudAutocomplete<SalesProductLookup>>().Last();
        Assert.False(product.Instance.Disabled);
        Assert.Null(product.Instance.MaxItems);
        var all = await product.Instance.SearchFunc!("کالای آزمایشی", default)!;
        Assert.Equal(25, all!.Count());
        await cut.InvokeAsync(() => product.Instance.OpenMenuAsync());
        provider.WaitForAssertion(() => Assert.Equal(25, provider.FindAll(".mud-list-item").Count));
        Assert.Equal(410025, Assert.Single((await product.Instance.SearchFunc!("SKU-025", default)!)!).Id);
        Assert.Equal(410025, Assert.Single((await product.Instance.SearchFunc!("SKU-۰۲۵", default)!)!).Id);
        product.Find("input").Input("SKU-025");
        provider.WaitForAssertion(() => Assert.Single(provider.FindAll(".mud-list-item")));
        await cut.InvokeAsync(() => provider.Find(".mud-list-item").Click());
        cut.Find("[data-add-row]").Click();
        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindComponents<MudAutocomplete<SalesProductLookup>>().Count));
        Assert.Equal(api.Products[24], cut.FindComponents<MudAutocomplete<SalesProductLookup>>()[0].Instance.GetState(x => x.Value));
        Assert.False(cut.FindComponents<MudAutocomplete<SalesProductLookup>>()[1].Instance.Disabled);
        Assert.All(cut.FindAll("input[role='combobox']"), input => Assert.DoesNotContain("410025", input.GetAttribute("value") ?? ""));
        Assert.All(cut.FindAll("input[role='combobox']"), input => Assert.NotEqual("0", input.GetAttribute("value")));
    }

    [Fact]
    public async Task Header_group_is_next_to_customer_and_shared_by_every_row()
    {
        var api = new FakeSalesApi();
        await using var ctx = Context(api);
        var cut = ctx.Render<SalesOrderWindow>();
        cut.Find("[data-add-row]").Click();
        var group = Assert.Single(cut.FindComponents<MudSelect<long?>>());
        Assert.Contains("مشتری", cut.Find(".sales-header > :first-child").TextContent);
        Assert.Contains("گروه کالا", cut.Find(".sales-header > :nth-child(2)").TextContent);
        Assert.DoesNotContain("گروه کالا", cut.Find("table").TextContent);
        await cut.InvokeAsync(() => group.Instance.ValueChanged.InvokeAsync((long?)997));
        Assert.Single(api.Paths, x => x == "/api/sales/product-groups/997/products?groupingId=576");
        cut.Find("[data-add-row]").Click();
        foreach (var product in cut.FindComponents<MudAutocomplete<SalesProductLookup>>())
        {
            Assert.False(product.Instance.Disabled);
            Assert.Null(product.Instance.MaxItems);
            Assert.Equal(api.Products, await product.Instance.SearchFunc!("", default)!);
        }
        Assert.All(cut.FindComponents<MudAutocomplete<SalesProductLookup>>(), x => Assert.Null(x.Instance.GetState(y => y.Value)));
    }

    [Fact]
    public async Task Changing_group_immediately_clears_all_products_but_preserves_other_row_fields()
    {
        var pendingProducts = new TaskCompletionSource<List<SalesProductLookup>>();
        var api = new FakeSalesApi();
        await using var ctx = Context(api);
        var cut = ctx.Render<SalesOrderWindow>();
        var group = cut.FindComponents<MudSelect<long?>>().Single();
        await cut.InvokeAsync(() => group.Instance.ValueChanged.InvokeAsync((long?)997));
        cut.Find("[data-add-row]").Click();
        var oldProduct = cut.FindComponents<MudAutocomplete<SalesProductLookup>>()[0].Instance;
        for (var i = 0; i < 2; i++)
        {
            var index = i;
            await cut.InvokeAsync(() => cut.FindComponents<MudAutocomplete<SalesProductLookup>>()[index].Instance.ValueChanged.InvokeAsync(api.Products[index]));
            cut.FindAll("input[data-quantity]")[index].Input("۱۲٫۵");
            Assert.Equal("کیلوگرم", cut.FindAll("[data-unit-display]")[index].TextContent.Trim());
            cut.FindComponents<MudTextField<string>>().Where(x => x.Instance.Label == "یادداشت قلم").ElementAt(index).Find("input").Change("یادداشت محفوظ");
        }
        api.ProductLoader = _ => pendingProducts.Task;
        Task? pending = null;
        await cut.InvokeAsync(() => { pending = group.Instance.ValueChanged.InvokeAsync((long?)998); });
        Assert.Contains("کالاهای انتخاب‌شده در همه ردیف‌ها پاک شدند", cut.Find("[data-products-cleared]").TextContent);
        Assert.All(cut.FindComponents<MudAutocomplete<SalesProductLookup>>(), x =>
        {
            Assert.True(x.Instance.Disabled);
            Assert.Null(x.Instance.GetState(y => y.Value));
        });
        Assert.Empty(await cut.FindComponents<MudAutocomplete<SalesProductLookup>>()[0].Instance.SearchFunc!("", default)!);
        // A delayed callback from an old autocomplete must not restore a previous group's product.
        await cut.InvokeAsync(() => oldProduct.ValueChanged.InvokeAsync(api.Products[0]));
        Assert.All(cut.FindComponents<MudAutocomplete<SalesProductLookup>>(), x => Assert.Null(x.Instance.GetState(y => y.Value)));
        pendingProducts.SetResult([new SalesProductLookup(55, "کالای جدید", "NEW", UnitId: 2, UnitName: "کیلوگرم")]);
        await pending!;
        Assert.All(cut.FindAll("input[data-quantity]"), x => Assert.Equal("۱۲٫۵", x.GetAttribute("value")));
        Assert.All(cut.FindAll("[data-unit-display]"), x => Assert.Equal("", x.TextContent.Trim()));
        Assert.All(cut.FindComponents<MudTextField<string>>().Where(x => x.Instance.Label == "یادداشت قلم"), x => Assert.Equal("یادداشت محفوظ", x.Find("input").GetAttribute("value")));
        Assert.Contains("۲۵", cut.Find("[data-total]").TextContent);
        Assert.All(cut.FindComponents<MudAutocomplete<SalesProductLookup>>().Skip(1), x => Assert.False(x.Instance.Disabled));
    }

    [Fact]
    public async Task Persian_order_date_and_input_digits_are_rendered()
    {
        await using var ctx = Context(new FakeSalesApi());
        var cut = ctx.Render<SalesOrderWindow>();
        var date = cut.FindComponent<Erp.UI.Shared.Forms.ErpDatePicker>();
        Assert.Matches("^[۰-۹]{4}/[۰-۹]{2}/[۰-۹]{2}$", date.Find("input").GetAttribute("value")!);
        cut.Find("input[data-quantity]").Input("123.5");
        Assert.Equal("۱۲۳٫۵", cut.Find("input[data-quantity]").GetAttribute("value"));
    }

    [Fact]
    public async Task Out_of_order_group_responses_do_not_replace_new_selection_or_other_rows()
    {
        var old = new TaskCompletionSource<List<SalesProductLookup>>();
        var api = new FakeSalesApi { ProductLoader = path => path.Contains("/997/", StringComparison.Ordinal) ? old.Task : Task.FromResult(new List<SalesProductLookup> { new(55, "کالای جدید", "NEW", UnitId: 2, UnitName: "کیلوگرم") }) };
        await using var ctx = Context(api);
        var provider = ctx.Render<MudPopoverProvider>();
        var cut = ctx.Render<SalesOrderWindow>();
        var group = cut.FindComponents<MudSelect<long?>>().Single();
        Task? pending = null;
        await cut.InvokeAsync(() => { pending = group.Instance.ValueChanged.InvokeAsync((long?)997); });
        await cut.InvokeAsync(() => group.Instance.ValueChanged.InvokeAsync((long?)998));
        var product = cut.FindComponents<MudAutocomplete<SalesProductLookup>>().Last();
        await cut.InvokeAsync(() => product.Instance.ValueChanged.InvokeAsync(new SalesProductLookup(55, "کالای جدید", "NEW", UnitId: 2, UnitName: "کیلوگرم")));
        cut.Find("[data-add-row]").Click();
        old.SetResult([new SalesProductLookup(66, "کالای قدیمی", null, UnitId: 2, UnitName: "کیلوگرم")]);
        await pending!;
        var current = cut.FindComponents<MudAutocomplete<SalesProductLookup>>()[0];
        Assert.Equal(55, current.Instance.GetState(x => x.Value)!.Id);
        Assert.Equal(55, Assert.Single((await current.Instance.SearchFunc!("", default)!)!).Id);
        Assert.False(cut.FindComponents<MudAutocomplete<SalesProductLookup>>()[1].Instance.Disabled);
    }

    [Fact]
    public async Task Register_submits_all_edited_rows_and_cancel_resets_without_write()
    {
        var api = new FakeSalesApi();
        await using var ctx = Context(api);
        var cut = ctx.Render<SalesOrderWindow>();
        var customer = cut.FindComponents<MudAutocomplete<SalesLookup>>()[0];
        await cut.InvokeAsync(() => customer.Instance.ValueChanged.InvokeAsync(new SalesLookup(20001, "مشتری آزمایشی")));
        var number = cut.FindComponents<MudTextField<string>>().Single(x => x.Instance.Label == "شماره سفارش");
        Assert.True(number.Instance.ReadOnly);
        var salesType = cut.FindComponents<MudSelect<int?>>().Single(x => x.Instance.Label == "نوع فروش");
        await cut.InvokeAsync(() => salesType.Instance.ValueChanged.InvokeAsync((int?)1));
        cut.Find("[data-add-row]").Click();
        for (var i = 0; i < 2; i++)
        {
            var index = i;
            if (index == 0) await cut.InvokeAsync(() => cut.FindComponents<MudSelect<long?>>().Single().Instance.ValueChanged.InvokeAsync((long?)997));
            await cut.InvokeAsync(() => cut.FindComponents<MudAutocomplete<SalesProductLookup>>()[index].Instance.ValueChanged.InvokeAsync(api.Products[index]));
            cut.FindAll("input[data-quantity]")[index].Input(index == 0 ? "۱۲٫۵" : "۳");
            Assert.Equal("کیلوگرم", cut.FindAll("[data-unit-display]")[index].TextContent.Trim());
        }
        Assert.False(cut.Find("[data-register]").HasAttribute("disabled"));
        cut.Find("[data-register]").Click();
        cut.WaitForAssertion(() => Assert.NotNull(api.Created));
        Assert.Equal(997, api.Created!.HeaderProductGroupId);
        Assert.Equal("", api.Created.OrderNumber);
        Assert.Equal(new decimal[] { 12.5m, 3m }, api.Created.Items.Select(x => x.Quantity));
        Assert.Equal(new long[] { 410001, 410002 }, api.Created.Items.Select(x => x.ProductId));
        Assert.All(api.Created.Items, x => Assert.Equal(2, x.UnitId)); // unit comes from the selected product
        Assert.Contains("/api/sales/orders/67891", api.Paths);
        Assert.DoesNotContain("67891", cut.Find("[data-testid='sales-order-window']").TextContent);
        Assert.Contains("۰۵۲۶۸۰۰۰۱", cut.Find(".mud-alert").TextContent);
        cut.Find("[data-cancel]").Click();
        Assert.Single(cut.FindAll("tbody tr"));
        Assert.Equal("", number.Find("input").GetAttribute("value"));
        Assert.True(cut.Find("[data-register]").HasAttribute("disabled"));
    }

    [Fact]
    public async Task Clearing_group_clears_product_without_requesting_zero_and_errors_stay_in_header()
    {
        var api = new FakeSalesApi { ProductLoader = _ => Task.FromException<List<SalesProductLookup>>(new InvalidOperationException("دریافت ناموفق")) };
        await using var ctx = Context(api);
        var cut = ctx.Render<SalesOrderWindow>();
        var group = cut.FindComponents<MudSelect<long?>>().Single();
        await cut.InvokeAsync(() => group.Instance.ValueChanged.InvokeAsync((long?)997));
        Assert.Contains("دریافت ناموفق", cut.Find(".sales-header [role='alert']").TextContent);
        await cut.InvokeAsync(() => group.Instance.ValueChanged.InvokeAsync((long?)null));
        Assert.True(cut.FindComponents<MudAutocomplete<SalesProductLookup>>().Last().Instance.Disabled);
        Assert.Empty(cut.FindAll(".sales-header [role='alert']"));
        Assert.DoesNotContain(api.Paths, path => path.Contains("/0/", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("۰")]
    [InlineData("-1")]
    [InlineData("۱٫۱۲۳۴۵")]
    [InlineData("abc")]
    [InlineData("۱۰۰۰۰۰۰۰۰۰۰۰۰۰۰")]
    public async Task Invalid_quantity_is_not_in_total_and_prevents_register(string quantity)
    {
        await using var ctx = Context(new FakeSalesApi());
        var cut = ctx.Render<SalesOrderWindow>();
        cut.Find("input[data-quantity]").Input(quantity);
        Assert.Equal("true", cut.Find("input[data-quantity]").GetAttribute("aria-invalid"));
        Assert.Contains("۰", cut.Find("[data-total]").TextContent);
        Assert.True(cut.Find("[data-register]").HasAttribute("disabled"));
    }

    [Fact]
    public async Task Order_readback_is_readonly_and_never_resubmits()
    {
        var api = new FakeSalesApi();
        await api.CreateAsync(new("", 20001, new(2026, 12, 13), 1, null, [new(410001, 2, 2, null)], 997));
        await using var ctx = Context(api);
        var cut = ctx.Render<SalesOrderWindow>(p => p.Add(x => x.OrderId, 67891));
        cut.WaitForAssertion(() => Assert.Contains("۰۵۲۶۸۰۰۰۱۰۱", cut.Find("tbody").TextContent));
        Assert.True(cut.Find("[data-register]").HasAttribute("disabled"));
        Assert.True(cut.Find("input[data-quantity]").HasAttribute("disabled"));
        Assert.Contains("/api/sales/orders/67891", api.Paths);
    }

    [Fact]
    public async Task Server_list_loads_page_and_rowclick_opens_exact_readback()
    {
        var api = new FakeSalesApi();
        await api.CreateAsync(new("", 20001, new(2026, 12, 13), 1, null, [new(410001, 2, 2, null)], 997));
        await using var ctx = Context(api);
        var cut = ctx.Render<SalesOrderListWindow>();
        cut.WaitForAssertion(() => Assert.Contains(api.Paths, x => x.StartsWith("/api/sales/orders?page=1&pageSize=20", StringComparison.Ordinal)));
        var grid = cut.FindComponent<MudDataGrid<SalesOrderListRow>>();
        await cut.InvokeAsync(() => grid.Instance.RowClick.InvokeAsync(new DataGridRowClickEventArgs<SalesOrderListRow>(new(), new(67891, "052680001", 20001, "مشتری آزمایشی", 997, new(2026, 12, 13), 1, 2), 0)));
        cut.WaitForAssertion(() => Assert.Equal(67891, cut.FindComponent<SalesOrderWindow>().Instance.OrderId));
        Assert.Contains("/api/sales/orders/67891", api.Paths);
    }

    [Fact]
    public async Task Entry_mode_hides_item_number_column_and_readback_shows_it_in_a_normal_cell()
    {
        var api = new FakeSalesApi();
        await using var ctx = Context(api);
        var cut = ctx.Render<SalesOrderWindow>();
        Assert.DoesNotContain("شماره قلم", cut.Find("thead").TextContent);
        Assert.Empty(cut.FindAll("td.sales-item-number"));

        await api.CreateAsync(new("", 20001, new(2026, 12, 13), 1, null, [new(410001, 2, 2, null)], 997));
        var view = ctx.Render<SalesOrderWindow>(p => p.Add(x => x.OrderId, 67891));
        view.WaitForAssertion(() => Assert.Contains("شماره قلم", view.Find("thead").TextContent));
        view.WaitForAssertion(() => Assert.Contains("۰۵۲۶۸۰۰۰۱۰۱", view.Find("td.sales-item-number").TextContent));
        // The item number must not be rendered inside the row-number cell nor with an error styling.
        Assert.DoesNotContain("۰۵۲۶۸۰۰۰۱۰۱", view.Find("td.sales-row-number").TextContent);
        Assert.Empty(view.FindAll("td.sales-row-number small"));
    }

    [Fact]
    public async Task Edit_mode_enables_form_and_saves_changes_with_item_ids_via_put()
    {
        var api = new FakeSalesApi();
        await api.CreateAsync(new("", 20001, new(2026, 12, 13), 1, null, [new(410001, 2, 2, null), new(410002, 3, 2, null)], 997));
        await using var ctx = Context(api);
        var cut = ctx.Render<SalesOrderWindow>(p => p.Add(x => x.OrderId, 67891).Add(x => x.StartEditable, true));
        cut.WaitForAssertion(() => Assert.False(cut.Find("input[data-quantity]").HasAttribute("disabled")));
        Assert.Contains("ذخیره تغییرات", cut.Find("[data-register]").TextContent);
        cut.FindAll("input[data-quantity]")[0].Input("۷");
        cut.Find("[data-register]").Click();
        cut.WaitForAssertion(() => Assert.NotNull(api.Updated));
        Assert.Equal(997, api.Updated!.HeaderProductGroupId);
        Assert.Equal(new decimal[] { 7, 3 }, api.Updated.Items.Select(x => x.Quantity));
        Assert.Equal(new int?[] { 1, 2 }, api.Updated.Items.Select(x => x.ItemId));
        Assert.Contains("به‌روزرسانی شد", cut.Find(".mud-alert").TextContent);
        cut.WaitForAssertion(() => Assert.True(cut.Find("[data-register]").HasAttribute("disabled")));
    }

    [Fact]
    public async Task List_edit_button_opens_editable_form_and_delete_requires_confirmation()
    {
        var api = new FakeSalesApi();
        await api.CreateAsync(new("", 20001, new(2026, 12, 13), 1, null, [new(410001, 2, 2, null)], 997));
        await using var ctx = Context(api);
        var cut = ctx.Render<SalesOrderListWindow>();
        cut.WaitForAssertion(() => Assert.Contains(api.Paths, x => x.StartsWith("/api/sales/orders?page=1&pageSize=20", StringComparison.Ordinal)));
        cut.Find("[data-edit]").Click();
        cut.WaitForAssertion(() => Assert.Equal(67891, cut.FindComponent<SalesOrderWindow>().Instance.OrderId));
        Assert.True(cut.FindComponent<SalesOrderWindow>().Instance.StartEditable);
        // Cancel in edit mode reverts to the read-only view; the list back button returns to the grid.
        cut.FindComponent<SalesOrderWindow>().Find("[data-cancel]").Click();
        cut.WaitForAssertion(() => Assert.Contains(cut.FindAll("button"), b => b.TextContent.Contains("بازگشت به لیست")));
        var back = cut.FindAll("button").Single(b => b.TextContent.Contains("بازگشت به لیست"));
        back.Click();
        cut.Find("[data-delete]").Click();
        Assert.NotNull(cut.Find("[data-confirm-delete]"));
        Assert.Contains("۰۵۲۶۸۰۰۰۱", cut.Find("[data-confirm-delete]").TextContent);
        cut.Find("[data-confirm-cancel]").Click();
        Assert.Empty(cut.FindAll("[data-confirm-delete]"));
        Assert.Null(api.DeletedId);
        cut.Find("[data-delete]").Click();
        cut.Find("[data-confirm-ok]").Click();
        cut.WaitForAssertion(() => Assert.Equal(67891, api.DeletedId));
        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll("[data-confirm-delete]")));
        Assert.Contains("/api/sales/orders/67891", api.Paths);
    }

    [Fact]
    public async Task Enter_in_quantity_adds_next_row_via_shortcut()
    {
        var api = new FakeSalesApi();
        await using var ctx = Context(api);
        var cut = ctx.Render<SalesOrderWindow>();
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll("tbody tr")));
        var shell = cut.FindComponent<ErpWindowContent>();
        await cut.InvokeAsync(() => shell.Instance.OnShortcut("quantity-enter:0"));
        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll("tbody tr").Count));
        await cut.InvokeAsync(() => shell.Instance.OnShortcut("quantity-enter:0"));
        Assert.Equal(2, cut.FindAll("tbody tr").Count);
    }

    [Fact]
    public async Task Copy_as_new_prefills_form_without_item_numbers_and_registers_new_order()
    {
        var api = new FakeSalesApi
        {
            Existing = new SalesOrderResponse(67891, "052680001", 20001, new DateOnly(2026, 12, 13), 1, 1, 987654, "یادداشت منبع",
                [new SalesOrderItemResponse(11, 410001, 5, 2, "یادداشت قلم", "05268000101")], 997)
        };
        await using var ctx = Context(api);
        var cut = ctx.Render<SalesOrderWindow>(p => p.Add(x => x.OrderId, 67891).Add(x => x.CopyAsNew, true));
        cut.WaitForAssertion(() => Assert.Contains("/api/sales/orders/67891", api.Paths));
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll("tbody tr")));
        Assert.Equal("۵", cut.Find("[data-quantity]").GetAttribute("value"));
        Assert.DoesNotContain("شماره قلم", cut.Find("thead").TextContent);
        Assert.False(cut.Find("footer [data-register]").HasAttribute("disabled"));
        cut.Find("footer [data-register]").Click();
        cut.WaitForAssertion(() => Assert.NotNull(api.Created));
        var item = Assert.Single(api.Created!.Items);
        Assert.Equal(410001, item.ProductId);
        Assert.Equal(5m, item.Quantity);
        Assert.Equal("یادداشت قلم", item.Notes);
    }

    [Fact]
    public async Task Failed_create_keeps_dirty_guard_and_shows_persian_error()
    {
        var api = new FakeSalesApi();
        await using var ctx = Context(api);
        var cut = ctx.Render<SalesOrderWindow>();
        await FillMinimalOrderAsync(cut, api);
        api.CreateError = new InvalidOperationException("network down");
        cut.Find("[data-register]").Click();
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find(".mud-alert")));
        Assert.Contains("انجام درخواست ناموفق", cut.Find(".mud-alert").TextContent);
        Assert.NotNull(cut.Find("[data-dirty-dot]"));
        Assert.True(cut.FindComponent<ErpCrudPage>().Instance.IsDirty);
    }

    [Fact]
    public async Task Failed_update_keeps_dirty_and_form_remains_editable()
    {
        var api = new FakeSalesApi();
        await api.CreateAsync(new("", 20001, new(2026, 12, 13), 1, null, [new(410001, 2, 2, null)], 997));
        await using var ctx = Context(api);
        var cut = ctx.Render<SalesOrderWindow>(p => p.Add(x => x.OrderId, 67891).Add(x => x.StartEditable, true));
        cut.WaitForAssertion(() => Assert.False(cut.Find("input[data-quantity]").HasAttribute("disabled")));
        cut.Find("input[data-quantity]").Input("۷");
        api.UpdateError = new InvalidOperationException("update failed");
        cut.Find("[data-register]").Click();
        cut.WaitForAssertion(() => Assert.Contains("انجام درخواست ناموفق", cut.Find(".mud-alert").TextContent));
        Assert.NotNull(cut.Find("[data-dirty-dot]"));
        Assert.True(cut.FindComponent<ErpCrudPage>().Instance.IsDirty);
        Assert.Contains("ذخیره تغییرات", cut.Find("[data-register]").TextContent);
        Assert.False(cut.Find("[data-register]").HasAttribute("disabled"));
    }

    [Fact]
    public async Task Readback_failure_after_create_keeps_dirty_and_never_resubmits()
    {
        var api = new FakeSalesApi();
        await using var ctx = Context(api);
        var cut = ctx.Render<SalesOrderWindow>();
        await FillMinimalOrderAsync(cut, api);
        api.OrderReadError = new InvalidOperationException("readback failed");
        cut.Find("[data-register]").Click();
        cut.WaitForAssertion(() => Assert.Contains("انجام درخواست ناموفق", cut.Find(".mud-alert").TextContent));
        Assert.NotNull(api.Created);
        Assert.NotNull(cut.Find("[data-dirty-dot]"));
        Assert.True(cut.FindComponent<ErpCrudPage>().Instance.IsDirty);
        Assert.True(cut.Find("[data-register]").HasAttribute("disabled"));
    }

    [Fact]
    public async Task Inline_edit_back_requires_confirmation_while_dirty()
    {
        var api = new FakeSalesApi();
        await api.CreateAsync(new("", 20001, new(2026, 12, 13), 1, null, [new(410001, 2, 2, null)], 997));
        await using var ctx = Context(api);
        var cut = ctx.Render<SalesOrderListWindow>();
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("tbody tr")));
        cut.Find("[data-edit]").Click();
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("[data-testid='sales-order-window']")));
        cut.WaitForAssertion(() => Assert.False(cut.Find("input[data-quantity]").HasAttribute("disabled")));
        cut.Find("input[data-quantity]").Input("۷");
        cut.Find("[data-back-to-list]").Click();
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("[data-close-confirm]")));
        Assert.NotNull(cut.Find("[data-testid='sales-order-window']"));
        cut.Find("[data-close-confirm-cancel]").Click();
        Assert.NotNull(cut.Find("[data-testid='sales-order-window']"));
        cut.Find("[data-back-to-list]").Click();
        cut.Find("[data-close-confirm-ok]").Click();
        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll("[data-testid='sales-order-window']")));
        Assert.NotEmpty(cut.FindAll("[data-testid='sales-order-list']"));
    }

    [Fact]
    public async Task Dirty_form_after_failed_save_blocks_window_close()
    {
        var state = new DesktopState();
        var descriptor = (await new Erp.UI.Shared.Registry.InMemoryWindowRegistry().GetWindowsAsync(CancellationToken.None)).First();
        var window = state.Open(descriptor);
        var api = new FakeSalesApi();
        await using var ctx = Context(api);
        var cut = ctx.Render<CascadingValue<WindowContext>>(p => p
            .Add(x => x.Value, new WindowContext(state, window.Id))
            .Add(x => x.ChildContent, (RenderFragment)(builder =>
            {
                builder.OpenComponent<SalesOrderWindow>(0);
                builder.CloseComponent();
            })));
        await FillMinimalOrderAsync(cut.FindComponent<SalesOrderWindow>(), api);
        api.CreateError = new InvalidOperationException("save failed");
        await cut.InvokeAsync(() => cut.FindComponent<SalesOrderWindow>().Find("[data-register]").Click());
        cut.WaitForAssertion(() => Assert.True(cut.FindComponent<ErpCrudPage>().Instance.IsDirty));
        var allowed = await cut.InvokeAsync(() => state.RequestCloseAsync(window.Id));
        Assert.False(allowed);
        Assert.Contains(state.Windows, w => w.Id == window.Id);
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("[data-close-confirm]")));
    }

    [Fact]
    public async Task Cancelled_or_english_errors_never_reach_the_user_as_english_messages()
    {
        var api = new FakeSalesApi { OrdersError = new OperationCanceledException("The operation was canceled.") };
        await using var ctx = Context(api);
        var cut = ctx.Render<SalesOrderListWindow>();
        cut.WaitForAssertion(() => Assert.Contains("داده‌ای یافت نشد", cut.Markup));
        Assert.DoesNotContain("canceled", cut.Markup, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("The operation", cut.Markup, StringComparison.OrdinalIgnoreCase);
        Assert.Null(ErpErrorText.UserMessage(new OperationCanceledException("The operation was canceled.")));
        Assert.Equal("انجام درخواست ناموفق بود. لطفاً دوباره تلاش کنید.", ErpErrorText.UserMessage(new InvalidOperationException("network down")));

        var failing = new FakeSalesApi { OrdersError = new InvalidOperationException("network down") };
        await using var ctx2 = Context(failing);
        var cut2 = ctx2.Render<SalesOrderListWindow>();
        cut2.WaitForAssertion(() => Assert.NotEmpty(cut2.FindAll("[data-load-error]")));
        var text = cut2.Find("[data-load-error]").TextContent;
        Assert.Contains("انجام درخواست ناموفق", text);
        Assert.DoesNotContain("network down", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Bulk_delete_confirm_renders_immediately_and_clears_selection_and_counter()
    {
        var api = new FakeSalesApi();
        api.OrderRows.Add(new(67892, "052680002", 20001, "مشتری آزمایشی", 997, new(2026, 12, 13), 1, 3));
        await using var ctx = Context(api);
        var cut = ctx.Render<SalesOrderListWindow>();
        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll("[data-select]").Count));
        await cut.InvokeAsync(() => cut.Find("[data-select-all]").Change(true));
        cut.WaitForAssertion(() => Assert.Equal("۲ انتخاب‌شده", cut.Find("[data-selection-count]").TextContent.Trim()));
        await cut.InvokeAsync(() => cut.Find("[data-bulk-delete]").Click());
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("[data-confirm-bulk-delete]")));
        Assert.Contains("۲", cut.Find("[data-confirm-bulk-delete]").TextContent);
        await cut.InvokeAsync(() => cut.Find("[data-bulk-confirm-ok]").Click());
        cut.WaitForAssertion(() => Assert.Equal(new[] { 67891, 67892 }, api.DeleteCalls.OrderBy(x => x).ToArray()));
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("[data-bulk-result]")));
        Assert.Empty(cut.FindAll("[data-selection-count]"));
        Assert.Empty(cut.FindAll("[data-confirm-bulk-delete]"));
    }

    [Fact]
    public async Task Bulk_delete_partial_failure_reports_real_result_and_continues()
    {
        var api = new FakeSalesApi();
        api.OrderRows.Add(new(67892, "052680002", 20001, "مشتری آزمایشی", 997, new(2026, 12, 13), 1, 3));
        api.DeleteError = id => id == 67892 ? new InvalidOperationException("delete failed") : null;
        await using var ctx = Context(api);
        var cut = ctx.Render<SalesOrderListWindow>();
        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll("[data-select]").Count));
        await cut.InvokeAsync(() => cut.Find("[data-select-all]").Change(true));
        await cut.InvokeAsync(() => cut.Find("[data-bulk-delete]").Click());
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("[data-confirm-bulk-delete]")));
        await cut.InvokeAsync(() => cut.Find("[data-bulk-confirm-ok]").Click());
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("[data-list-error]")));
        var error = cut.Find("[data-list-error]").TextContent;
        Assert.Contains("حذف گروهی ناقص بود", error);
        Assert.Contains("۱ از ۲", error);
        Assert.Contains("۰۵۲۶۸۰۰۰۲", error);
        Assert.Equal(new[] { 67891, 67892 }, api.DeleteCalls.OrderBy(x => x).ToArray());
        Assert.Empty(cut.FindAll("[data-selection-count]"));
    }

    [Fact]
    public async Task Bulk_status_is_not_wired_without_approved_transition_contract()
    {
        var api = new FakeSalesApi();
        await using var ctx = Context(api);
        var cut = ctx.Render<SalesOrderListWindow>();
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("[data-select]")));
        await cut.InvokeAsync(() => cut.Find("[data-select]").Change(true));
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("[data-bulk-delete]")));
        Assert.Empty(cut.FindAll("[data-bulk-status]"));
    }

    private static async Task FillMinimalOrderAsync(IRenderedComponent<SalesOrderWindow> cut, FakeSalesApi api)
    {
        var customer = cut.FindComponents<MudAutocomplete<SalesLookup>>()[0];
        await cut.InvokeAsync(() => customer.Instance.ValueChanged.InvokeAsync(new SalesLookup(20001, "مشتری آزمایشی", "C-01")));
        var salesType = cut.FindComponents<MudSelect<int?>>().Single(x => x.Instance.Label == "نوع فروش");
        await cut.InvokeAsync(() => salesType.Instance.ValueChanged.InvokeAsync((int?)1));
        await cut.InvokeAsync(() => cut.FindComponents<MudSelect<long?>>().Single().Instance.ValueChanged.InvokeAsync((long?)997));
        await cut.InvokeAsync(() => cut.FindComponents<MudAutocomplete<SalesProductLookup>>()[0].Instance.ValueChanged.InvokeAsync(api.Products[0]));
        cut.Find("input[data-quantity]").Input("۱۲٫۵");
    }

    internal sealed class FakeSalesApi : ISalesApi
    {
        public List<string> Paths { get; } = [];
        public CreateSalesOrderRequest? Created { get; private set; }
        public UpdateSalesOrderRequest? Updated { get; private set; }
        public int CreateAttempts { get; private set; }
        public int UpdateAttempts { get; private set; }
        public List<CreateSalesOrderRequest> CreateRequests { get; } = [];
        public List<UpdateSalesOrderRequest> UpdateRequests { get; } = [];
        public Func<int, string>? CreateOrderNumberFactory { get; set; }
        public TaskCompletionSource<bool>? CreateGate { get; set; }
        public int? DeletedId { get; private set; }
        public Func<string, Task<List<SalesProductLookup>>>? ProductLoader { get; set; }
        public SalesOrderResponse? Existing { get; set; }
        public Exception? CreateError { get; set; }
        public Exception? UpdateError { get; set; }
        public Exception? OrderReadError { get; set; }
        public Exception? OrdersError { get; set; }
        public Func<int, Exception?>? DeleteError { get; set; }
        public List<int> DeleteCalls { get; } = [];
        public List<SalesOrderListRow> OrderRows { get; } =
        [
            new(67891, "052680001", 20001, "مشتری آزمایشی", 997, new(2026, 12, 13), 1, 2)
        ];
        public List<SalesProductLookup> Products { get; } = Enumerable.Range(1, 25).Select(i => new SalesProductLookup(410000 + i, $"کالای آزمایشی {i}", $"SKU-{i:000}", UnitId: 2, UnitName: "کیلوگرم")).ToList();
        public List<SalesLookup> ProductGroups { get; set; } = [new(997, "گروه اصلی", "G-01"), new(998, "گروه دوم", "G-02")];
        public List<SalesOrderFacetItem>? GroupFacetRows { get; set; }
        public Func<string, CancellationToken, Task<SalesOrderFacetPage>>? FacetOverride { get; set; }
        public async Task<T> GetAsync<T>(string path, CancellationToken cancellationToken = default)
        {
            Paths.Add(path);
            if (FacetOverride is not null && path.StartsWith("/api/sales/orders/facets?", StringComparison.Ordinal))
                return (T)(object)await FacetOverride(path, cancellationToken);
            object result = path switch
            {
                "/api/sales/customers?state=2" => new List<SalesLookup> { new(20001, "مشتری آزمایشی", "C-01") },
                "/api/sales/product-groups?groupingId=576" => ProductGroups,
                "/api/sales/configuration" => new SalesConfiguration([new(1, "داخلی")], [new(2, "کیلوگرم")], [new(1, "ثبت شده")]),
                _ when path.Contains("/products", StringComparison.Ordinal) => ProductLoader is null ? Products : await ProductLoader(path),
                _ when path.StartsWith("/api/sales/orders?", StringComparison.Ordinal) => OrdersPage(path),
                _ when path.StartsWith("/api/sales/orders/facets?", StringComparison.Ordinal) => FacetsPage(path),
                _ when path.StartsWith("/api/sales/orders/", StringComparison.Ordinal) => OrderReadError is not null ? throw OrderReadError : Existing is not null ? Existing : Response(Created!),
                _ => throw new InvalidOperationException(path)
            };
            return (T)result;
        }
        public Func<string, SalesOrderPage?>? OrdersOverride { get; set; }
        private SalesOrderPage OrdersPage(string path)
        {
            if (OrdersError is not null) throw OrdersError;
            if (OrdersOverride?.Invoke(path) is { } custom) return custom;
            var values = path.Contains('?')
                ? path[(path.IndexOf('?') + 1)..].Split('&', StringSplitOptions.RemoveEmptyEntries)
                    .Select(pair => pair.Split('=', 2))
                    .Where(pair => pair.Length == 2)
                    .ToDictionary(pair => pair[0], pair => Uri.UnescapeDataString(pair[1]), StringComparer.Ordinal)
                : [];
            var page = values.TryGetValue("page", out var p) && int.TryParse(p, out var pv) && pv > 0 ? pv : 1;
            var size = values.TryGetValue("pageSize", out var s) && int.TryParse(s, out var sv) && sv > 0 ? sv : 20;
            var items = OrderRows.Skip((page - 1) * size).Take(size).ToList();
            return new SalesOrderPage(items, OrderRows.Count, page, size);
        }
        private SalesOrderFacetPage FacetsPage(string path)
        {
            var values = path.Contains('?')
                ? path[(path.IndexOf('?') + 1)..].Split('&', StringSplitOptions.RemoveEmptyEntries)
                    .Select(pair => pair.Split('=', 2))
                    .Where(pair => pair.Length == 2)
                    .ToDictionary(pair => pair[0], pair => Uri.UnescapeDataString(pair[1]), StringComparer.Ordinal)
                : new Dictionary<string, string>(StringComparer.Ordinal);
            var field = values.TryGetValue("field", out var f) ? f : "customer";
            var search = values.TryGetValue("search", out var sr) ? sr : "";
            var page = values.TryGetValue("page", out var p) && int.TryParse(p, out var pv) && pv > 0 ? pv : 1;
            var size = values.TryGetValue("pageSize", out var s) && int.TryParse(s, out var sv) && sv > 0 ? sv : 20;
            List<SalesOrderFacetItem> all = field switch
            {
                "customer" => OrderRows.GroupBy(x => x.CustomerId).Select(g => new SalesOrderFacetItem(g.Key, g.First().CustomerName, g.Count())).ToList(),
                "group" => OrderRows.Where(x => x.HeaderProductGroupId != null).GroupBy(x => x.HeaderProductGroupId!.Value).Select(g => new SalesOrderFacetItem(g.Key, "", g.Count())).ToList(),
                _ => OrderRows.GroupBy(x => (long)x.OrderStatusId).Select(g => new SalesOrderFacetItem(g.Key, g.Key == 1 ? "ثبت شده" : "تأیید شده", g.Count())).ToList()
            };
            if (field == "group" && GroupFacetRows is not null) all = GroupFacetRows.ToList();
            if (field == "group" && !string.IsNullOrWhiteSpace(search))
            {
                all = long.TryParse(search, out var sid) ? all.Where(x => x.Id == sid).ToList() : [];
            }
            else if (!string.IsNullOrWhiteSpace(search))
            {
                all = all.Where(x => x.Label.Contains(search, StringComparison.CurrentCultureIgnoreCase) || x.Id.ToString(System.Globalization.CultureInfo.InvariantCulture).Contains(search, StringComparison.Ordinal)).ToList();
            }
            return new SalesOrderFacetPage(all.Skip((page - 1) * size).Take(size).ToList(), all.Count, page, size);
        }
        public async Task<SalesOrderResponse> CreateAsync(CreateSalesOrderRequest request, CancellationToken cancellationToken = default)
        {
            CreateAttempts++;
            CreateRequests.Add(request);
            if (CreateError is not null) throw CreateError;
            if (CreateGate is not null) await CreateGate.Task;
            Created = request;
            var orderNumber = CreateOrderNumberFactory?.Invoke(CreateAttempts) ?? "052680001";
            Existing = Response(request, orderNumber, 67890 + CreateAttempts);
            return Existing;
        }
        public Task<SalesOrderResponse> UpdateAsync(int id, UpdateSalesOrderRequest request, CancellationToken cancellationToken = default)
        {
            UpdateAttempts++;
            UpdateRequests.Add(request);
            if (UpdateError is not null) return Task.FromException<SalesOrderResponse>(UpdateError);
            Updated = request;
            Existing = Response(request);
            return Task.FromResult(Existing);
        }
        public Task DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            DeleteCalls.Add(id);
            if (DeleteError?.Invoke(id) is { } error) return Task.FromException(error);
            DeletedId = id;
            OrderRows.RemoveAll(x => x.Id == id);
            return Task.CompletedTask;
        }
        public List<SalesTrashRow> Trash { get; } = [new(555, "052680009", "مشتری حذف‌شده", new DateTimeOffset(2026, 12, 14, 9, 30, 0, TimeSpan.Zero))];
        public int? RestoredId { get; private set; }
        public Task<IReadOnlyList<SalesTrashRow>> GetTrashAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SalesTrashRow>>(Trash);
        public Task RestoreAsync(int id, CancellationToken cancellationToken = default)
        {
            RestoredId = id;
            Trash.RemoveAll(x => x.Id == id);
            return Task.CompletedTask;
        }
        public Task<IReadOnlyList<SalesHistoryRow>> GetHistoryAsync(int id, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SalesHistoryRow>>([
                new("ایجاد", 1, null, new DateTimeOffset(2026, 12, 13, 8, 0, 0, TimeSpan.Zero)),
                new("اصلاح", 2, null, new DateTimeOffset(2026, 12, 14, 10, 15, 0, TimeSpan.Zero))
            ]);
        private static SalesOrderResponse Response(CreateSalesOrderRequest request, string? orderNumber = null, int id = 67891)
        {
            var number = orderNumber ?? "052680001";
            return new(id, number, request.CustomerId, request.OrderDate, request.SalesTypeId, 1, null, request.Notes, request.Items.Select((x, i) => new SalesOrderItemResponse(i + 1, x.ProductId, x.Quantity, x.UnitId, x.Notes, number + (i + 1).ToString("D2"), x.SalesRequestedShipByDate, x.IsPriority)).ToList(), request.HeaderProductGroupId);
        }
        private static SalesOrderResponse Response(UpdateSalesOrderRequest request) => new(67891, "052680001", request.CustomerId, request.OrderDate, request.SalesTypeId, 1, null, request.Notes, request.Items.Select((x, i) => new SalesOrderItemResponse(x.ItemId ?? i + 1, x.ProductId, x.Quantity, x.UnitId, x.Notes, "052680001" + (i + 1).ToString("D2"), x.SalesRequestedShipByDate, x.IsPriority)).ToList(), request.HeaderProductGroupId);
    }
}
