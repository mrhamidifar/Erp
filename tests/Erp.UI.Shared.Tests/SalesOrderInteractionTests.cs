using Bunit;
using Erp.Contracts.Sales;
using Erp.UI.Shared.Sales;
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
        Assert.True(cut.FindComponents<MudAutocomplete<SalesLookup>>().Last().Instance.Disabled);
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
        var product = cut.FindComponents<MudAutocomplete<SalesLookup>>().Last();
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
        provider.Find(".mud-list-item").Click();
        cut.Find("[data-add-row]").Click();
        Assert.Equal(api.Products[24], cut.FindComponents<MudAutocomplete<SalesLookup>>()[1].Instance.GetState(x => x.Value));
        Assert.True(cut.FindComponents<MudAutocomplete<SalesLookup>>()[2].Instance.Disabled);
        Assert.All(cut.FindAll("input[role='combobox']"), input => Assert.DoesNotContain("410025", input.GetAttribute("value") ?? ""));
        Assert.All(cut.FindAll("input[role='combobox']"), input => Assert.NotEqual("0", input.GetAttribute("value")));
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
        var old = new TaskCompletionSource<List<SalesLookup>>();
        var api = new FakeSalesApi { ProductLoader = path => path.Contains("/997/", StringComparison.Ordinal) ? old.Task : Task.FromResult(new List<SalesLookup> { new(55, "کالای جدید", "NEW") }) };
        await using var ctx = Context(api);
        var provider = ctx.Render<MudPopoverProvider>();
        var cut = ctx.Render<SalesOrderWindow>();
        var group = cut.FindComponents<MudSelect<long?>>().Single();
        Task? pending = null;
        await cut.InvokeAsync(() => { pending = group.Instance.ValueChanged.InvokeAsync((long?)997); });
        await cut.InvokeAsync(() => group.Instance.ValueChanged.InvokeAsync((long?)998));
        var product = cut.FindComponents<MudAutocomplete<SalesLookup>>().Last();
        await cut.InvokeAsync(() => product.Instance.ValueChanged.InvokeAsync(new SalesLookup(55, "کالای جدید", "NEW")));
        cut.Find("[data-add-row]").Click();
        old.SetResult([new(66, "کالای قدیمی")]);
        await pending!;
        var current = cut.FindComponents<MudAutocomplete<SalesLookup>>()[1];
        Assert.Equal(55, current.Instance.GetState(x => x.Value)!.Id);
        Assert.Equal(55, Assert.Single((await current.Instance.SearchFunc!("", default)!)!).Id);
        Assert.True(cut.FindComponents<MudAutocomplete<SalesLookup>>()[2].Instance.Disabled);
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
        number.Find("input").Input("۱۲۳۴");
        var salesType = cut.FindComponents<MudSelect<int?>>().Single(x => x.Instance.Label == "نوع فروش");
        await cut.InvokeAsync(() => salesType.Instance.ValueChanged.InvokeAsync((int?)1));
        cut.Find("[data-add-row]").Click();
        for (var i = 0; i < 2; i++)
        {
            var index = i;
            await cut.InvokeAsync(() => cut.FindComponents<MudSelect<long?>>()[index].Instance.ValueChanged.InvokeAsync((long?)997));
            await cut.InvokeAsync(() => cut.FindComponents<MudAutocomplete<SalesLookup>>()[index + 1].Instance.ValueChanged.InvokeAsync(api.Products[index]));
            var unit = cut.FindComponents<MudSelect<int?>>().Where(x => x.Instance.Label == "واحد").ElementAt(index);
            await cut.InvokeAsync(() => unit.Instance.ValueChanged.InvokeAsync((int?)2));
            cut.FindAll("input[data-quantity]")[index].Input(index == 0 ? "۱۲٫۵" : "۳");
        }
        Assert.False(cut.Find("[data-register]").HasAttribute("disabled"));
        cut.Find("[data-register]").Click();
        cut.WaitForAssertion(() => Assert.NotNull(api.Created));
        Assert.Equal("1234", api.Created!.OrderNumber);
        Assert.Equal(new decimal[] { 12.5m, 3m }, api.Created.Items.Select(x => x.Quantity));
        Assert.Equal(new long[] { 410001, 410002 }, api.Created.Items.Select(x => x.ProductId));
        Assert.Contains("/api/sales/orders/67891", api.Paths);
        Assert.DoesNotContain("67891", cut.Find("[data-testid='sales-order-window']").TextContent);
        Assert.Contains("۱۲۳۴", cut.Find(".mud-alert").TextContent);
        cut.Find("[data-cancel]").Click();
        Assert.Single(cut.FindAll("tbody tr"));
        Assert.Equal("", number.Find("input").GetAttribute("value"));
        Assert.True(cut.Find("[data-register]").HasAttribute("disabled"));
    }

    [Fact]
    public async Task Clearing_group_clears_product_without_requesting_zero_and_errors_stay_on_row()
    {
        var api = new FakeSalesApi { ProductLoader = _ => Task.FromException<List<SalesLookup>>(new InvalidOperationException("دریافت ناموفق")) };
        await using var ctx = Context(api);
        var cut = ctx.Render<SalesOrderWindow>();
        var group = cut.FindComponents<MudSelect<long?>>().Single();
        await cut.InvokeAsync(() => group.Instance.ValueChanged.InvokeAsync((long?)997));
        Assert.Contains("دریافت ناموفق", cut.Find("tbody [role='alert']").TextContent);
        await cut.InvokeAsync(() => group.Instance.ValueChanged.InvokeAsync((long?)null));
        Assert.True(cut.FindComponents<MudAutocomplete<SalesLookup>>().Last().Instance.Disabled);
        Assert.Empty(cut.FindAll("tbody [role='alert']"));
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

    internal sealed class FakeSalesApi : ISalesApi
    {
        public List<string> Paths { get; } = [];
        public CreateSalesOrderRequest? Created { get; private set; }
        public Func<string, Task<List<SalesLookup>>>? ProductLoader { get; set; }
        public List<SalesLookup> Products { get; } = Enumerable.Range(1, 25).Select(i => new SalesLookup(410000 + i, $"کالای آزمایشی {i}", $"SKU-{i:000}")).ToList();
        public async Task<T> GetAsync<T>(string path, CancellationToken cancellationToken = default)
        {
            Paths.Add(path);
            object result = path switch
            {
                "/api/sales/customers?state=2" => new List<SalesLookup> { new(20001, "مشتری آزمایشی", "C-01") },
                "/api/sales/product-groups?groupingId=576" => new List<SalesLookup> { new(997, "گروه اصلی"), new(998, "گروه دوم") },
                "/api/sales/configuration" => new SalesConfiguration([new(1, "داخلی")], [new(2, "کیلوگرم")], []),
                _ when path.Contains("/products", StringComparison.Ordinal) => ProductLoader is null ? Products : await ProductLoader(path),
                _ when path.StartsWith("/api/sales/orders/", StringComparison.Ordinal) => Response(Created!),
                _ => throw new InvalidOperationException(path)
            };
            return (T)result;
        }
        public Task<SalesOrderResponse> CreateAsync(CreateSalesOrderRequest request, CancellationToken cancellationToken = default)
        {
            Created = request;
            return Task.FromResult(Response(request));
        }
        private static SalesOrderResponse Response(CreateSalesOrderRequest request) => new(67891, request.OrderNumber, request.CustomerId, request.OrderDate, request.SalesTypeId, 1, null, request.Notes, []);
    }
}
