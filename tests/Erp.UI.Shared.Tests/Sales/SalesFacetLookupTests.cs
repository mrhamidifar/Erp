using Bunit;
using Erp.Contracts.Sales;
using Erp.UI.Shared.Sales;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;

namespace Erp.UI.Shared.Tests;

public sealed class SalesFacetLookupTests
{
    private static BunitContext Context(ISalesApi api)
    {
        var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddMudServices();
        ctx.Services.AddSingleton(api);
        return ctx;
    }

    [Fact]
    public async Task Group_facet_search_reads_all_pages_without_40_request_loop_or_truncation()
    {
        var api = new SalesOrderInteractionTests.FakeSalesApi();
        var groups = new List<SalesLookup>();
        var facetRows = new List<SalesOrderFacetItem>();
        for (var i = 1; i <= 60; i++)
        {
            var matching = i <= 45;
            var id = 1000L + i;
            groups.Add(new(id, matching ? $"گروه هدف {i}" : $"گروه دیگر {i}", matching ? i.ToString("0000") : i.ToString("1000")));
            facetRows.Add(new SalesOrderFacetItem(id, "", 100 - i));
        }
        api.ProductGroups = groups;
        api.GroupFacetRows = facetRows;
        await using var ctx = Context(api);
        var cut = ctx.Render<SalesOrderListWindow>();
        cut.WaitForState(() => cut.FindAll("[data-col-filter='groupId']").Count == 1);

        await cut.InvokeAsync(() => cut.Find("[data-col-filter='groupId']").Click());
        cut.WaitForState(() => cut.FindAll("[data-facet-item]").Count == 30);

        cut.Find("[data-filter-search]").Input("هدف");
        await cut.InvokeAsync(() => cut.Find("[data-filter-search-go]").Click());
        cut.WaitForState(() => cut.FindAll("[data-facet-total]").Count == 1 && cut.Find("[data-facet-total]").TextContent.Contains("۳۰ از ۴۵"));
        Assert.Equal(30, cut.FindAll("[data-facet-item]").Count);
        Assert.DoesNotContain(api.Paths, p => p.Contains("/facets?field=group", StringComparison.Ordinal) && p.Contains("search=", StringComparison.Ordinal));
        var groupFacetRequests = api.Paths.Count(p => p.Contains("/facets?field=group", StringComparison.Ordinal));
        Assert.InRange(groupFacetRequests, 3, 5); // initial open (1) + full page reads (2 x 50/page); far below the old 40 per-id loop

        await cut.InvokeAsync(() => cut.Find("[data-facet-more]").Click());
        cut.WaitForState(() => cut.FindAll("[data-facet-item]").Count == 45);
        Assert.Equal(45, cut.FindAll("[data-facet-item]").Count);

        // Zero-leading code search still matches the exact code, not a truncated/guessed id.
        cut.Find("[data-filter-search]").Input("0001");
        await cut.InvokeAsync(() => cut.Find("[data-filter-search-go]").Click());
        cut.WaitForState(() => cut.FindAll("[data-facet-total]").Count == 1 && cut.Find("[data-facet-total]").TextContent.Contains("۱ از ۱"));
        Assert.Single(cut.FindAll("[data-facet-item='1001']"));
    }

    [Fact]
    public async Task Group_facet_new_search_cancels_previous_token_and_ignores_stale_response()
    {
        var api = new SalesOrderInteractionTests.FakeSalesApi();
        await using var ctx = Context(api);
        var cut = ctx.Render<SalesOrderListWindow>();
        cut.WaitForState(() => cut.FindAll("[data-col-filter='groupId']").Count == 1);
        await cut.InvokeAsync(() => cut.Find("[data-col-filter='groupId']").Click());
        cut.WaitForState(() => !cut.FindAll("[data-facet-loading]").Any());

        var first = new TaskCompletionSource<SalesOrderFacetPage>(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken firstToken = default;
        var searchCalls = 0;
        api.FacetOverride = async (path, ct) =>
        {
            if (!path.Contains("pageSize=50", StringComparison.Ordinal))
                return new SalesOrderFacetPage([new(997, "", 2), new(998, "", 1)], 2, 1, 30);
            searchCalls++;
            if (searchCalls == 1)
            {
                firstToken = ct;
                return await first.Task; // intentionally ignores cancellation to simulate a late stale response
            }
            return new SalesOrderFacetPage([new(997, "", 1)], 1, 1, 50);
        };

        cut.Find("[data-filter-search]").Input("گروه");
        var pending = cut.InvokeAsync(() => cut.Find("[data-filter-search-go]").Click());
        cut.WaitForState(() => searchCalls == 1);
        cut.Find("[data-filter-search]").Input("اصلی");
        await cut.InvokeAsync(() => cut.Find("[data-filter-search-go]").Click());
        cut.WaitForState(() => cut.FindAll("[data-facet-item='997']").Count == 1 && cut.Find("[data-facet-item='997'] .erp-filter-facet-count").TextContent == "۱");
        Assert.True(firstToken.IsCancellationRequested);

        first.SetResult(new SalesOrderFacetPage([new(997, "", 9)], 1, 1, 50));
        await pending;
        await Task.Delay(50);
        Assert.Equal("۱", cut.Find("[data-facet-item='997'] .erp-filter-facet-count").TextContent);
    }

    [Fact]
    public void Sales_routes_serialize_typed_requests_and_normalize_persian_digits()
    {
        var orderPath = SalesApiRoutes.Orders(new SalesOrderListRequest(
            Page: 2, PageSize: 20, CustomerId: 12, HeaderProductGroupId: 997, OrderNumber: "۰۵۲۶۸",
            DateFrom: new DateOnly(2026, 12, 1), DateTo: new DateOnly(2026, 12, 19), SortBy: "orderNumber",
            Descending: false, Filters: "statusId:equals:1"));
        Assert.Equal("/api/sales/orders?page=2&pageSize=20&sortBy=orderNumber&descending=false&customerId=12&headerProductGroupId=997&orderNumber=05268&dateFrom=2026-12-01&dateTo=2026-12-19&filters=statusId%3Aequals%3A1", orderPath);

        var facetPath = SalesApiRoutes.Facets(new SalesOrderFacetRequest("status", " ۱۲ ", 3, 30, "customerId:equals:12"));
        Assert.Equal("/api/sales/orders/facets?field=status&page=3&pageSize=30&filters=customerId%3Aequals%3A12&search=12", facetPath);
        Assert.Equal("/api/sales/orders/42", SalesApiRoutes.Order(42));
        Assert.Equal("/api/sales/product-groups/997/products?groupingId=576", SalesApiRoutes.ProductsInGroup(997));
    }
}
