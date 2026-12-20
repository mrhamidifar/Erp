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
        Assert.Equal(3, groupFacetRequests); // initial open (1) + full page reads (50 + 10); not the old 40 per-id loop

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
    [Fact]
    public async Task Group_facet_search_reads_every_paginated_facet_page_without_truncation_and_call_count_is_exact()
    {
        var api = new SalesOrderInteractionTests.FakeSalesApi();
        var groups = new List<SalesLookup>();
        var facetRows = new List<SalesOrderFacetItem>();
        for (var i = 1; i <= 120; i++)
        {
            var id = 1000L + i;
            groups.Add(new(id, $"گروه هدف {i}", i.ToString("0000")));
            facetRows.Add(new SalesOrderFacetItem(id, "", 300 - i));
        }
        api.ProductGroups = groups;
        api.GroupFacetRows = facetRows;
        await using var ctx = Context(api);
        var cut = ctx.Render<SalesOrderListWindow>();
        cut.WaitForState(() => cut.FindAll("[data-col-filter='groupId']").Count == 1);
        await cut.InvokeAsync(() => cut.Find("[data-col-filter='groupId']").Click());
        cut.WaitForState(() => cut.FindAll("[data-facet-item]").Count == 30 && cut.Find("[data-facet-total]").TextContent.Contains("۳۰ از ۱۲۰"));
        var initialCalls = api.Paths.Count(p => p.Contains("/facets?field=group", StringComparison.Ordinal));
        Assert.Equal(1, initialCalls);

        cut.Find("[data-filter-search]").Input("هدف");
        await cut.InvokeAsync(() => cut.Find("[data-filter-search-go]").Click());
        cut.WaitForAssertion(() => Assert.Equal(4, api.Paths.Count(p => p.Contains("/facets?field=group", StringComparison.Ordinal))));
        cut.WaitForAssertion(() => Assert.Contains("۳۰ از ۱۲۰", cut.Find("[data-facet-total]").TextContent));
        var pages = api.Paths.Where(p => p.Contains("/facets?field=group", StringComparison.Ordinal)).Select(Query).ToList();
        Assert.Equal(["1", "1", "2", "3"], pages.Select(q => q["page"]).ToArray());
        Assert.All(pages.Skip(1), q => Assert.Equal("50", q["pageSize"]));
        Assert.All(pages, q => Assert.False(q.ContainsKey("search")));

        for (var expected = 60; expected <= 120; expected += 30)
        {
            await cut.InvokeAsync(() => cut.Find("[data-facet-more]").Click());
            var target = expected;
            cut.WaitForAssertion(() => Assert.Equal(target, cut.FindAll("[data-facet-item]").Count));
        }
        Assert.Single(cut.FindAll("[data-facet-item='1120']"));
        cut.WaitForAssertion(() => Assert.Equal(13, api.Paths.Count(p => p.Contains("/facets?field=group", StringComparison.Ordinal))));
    }

    [Fact]
    public async Task Group_facet_search_cancels_in_flight_later_page_and_never_applies_stale_response()
    {
        var api = new SalesOrderInteractionTests.FakeSalesApi();
        var groups = new List<SalesLookup> { new(1001, "گروه ویژه", "0001") };
        var facetRows = new List<SalesOrderFacetItem> { new(1001, "", 5) };
        for (var i = 2; i <= 60; i++)
        {
            var id = 1000L + i;
            groups.Add(new(id, $"گروه هدف {i}", i.ToString("0000")));
            facetRows.Add(new SalesOrderFacetItem(id, "", 100 - i));
        }
        api.ProductGroups = groups;
        api.GroupFacetRows = facetRows;
        await using var ctx = Context(api);
        var cut = ctx.Render<SalesOrderListWindow>();
        cut.WaitForState(() => cut.FindAll("[data-col-filter='groupId']").Count == 1);
        await cut.InvokeAsync(() => cut.Find("[data-col-filter='groupId']").Click());
        cut.WaitForState(() => !cut.FindAll("[data-facet-loading]").Any());

        var secondPageEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseSecondPage = new TaskCompletionSource<SalesOrderFacetPage>(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken firstToken = default;
        var oldSearchCalls = 0;
        var newSearchStarted = false;
        api.FacetOverride = async (path, ct) =>
        {
            var query = Query(path);
            var page = int.Parse(query["page"]);
            var size = int.Parse(query["pageSize"]);
            if (size == 30)
                return new SalesOrderFacetPage(facetRows.Take(30).ToList(), facetRows.Count, page, size);
            if (!newSearchStarted)
            {
                oldSearchCalls++;
                if (page == 1) return new SalesOrderFacetPage(facetRows.Take(50).ToList(), facetRows.Count, page, size);
                if (page == 2)
                {
                    firstToken = ct;
                    secondPageEntered.SetResult();
                    return await releaseSecondPage.Task; // simulates a late provider response that ignores cancellation
                }
            }
            var fresh = facetRows.Select(x => x.Id == 1001 ? new SalesOrderFacetItem(1001, "", 900) : x).ToList();
            return new SalesOrderFacetPage(fresh.Skip((page - 1) * size).Take(size).ToList(), fresh.Count, page, size);
        };

        cut.Find("[data-filter-search]").Input("هدف");
        var oldSearch = cut.InvokeAsync(() => cut.Find("[data-filter-search-go]").Click());
        await secondPageEntered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        cut.Find("[data-filter-search]").Input("ویژه");
        newSearchStarted = true;
        await cut.InvokeAsync(() => cut.Find("[data-filter-search-go]").Click());
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll("[data-facet-item='1001']")));
        Assert.Equal("۹۰۰", cut.Find("[data-facet-item='1001'] .erp-filter-facet-count").TextContent);
        Assert.Contains("۱ از ۱", cut.Find("[data-facet-total]").TextContent);
        Assert.True(firstToken.IsCancellationRequested);

        releaseSecondPage.SetResult(new SalesOrderFacetPage(facetRows.Skip(50).ToList(), facetRows.Count, 2, 50));
        await oldSearch;
        await Task.Delay(50);
        Assert.Equal("۹۰۰", cut.Find("[data-facet-item='1001'] .erp-filter-facet-count").TextContent);
        Assert.Contains("۱ از ۱", cut.Find("[data-facet-total]").TextContent);
        Assert.Equal(2, oldSearchCalls); // page 1 + blocked page 2; cancellation stops a stale page 3 request
        Assert.Equal(5, api.Paths.Count(p => p.Contains("/facets?field=group", StringComparison.Ordinal)));
    }

    private static Dictionary<string, string> Query(string path)
    {
        var start = path.IndexOf('?');
        if (start < 0) return [];
        return path[(start + 1)..].Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(pair => pair.Split('=', 2))
            .Where(pair => pair.Length == 2)
            .ToDictionary(pair => pair[0], pair => Uri.UnescapeDataString(pair[1]), StringComparer.Ordinal);
    }

}
