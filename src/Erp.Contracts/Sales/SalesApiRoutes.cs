using System.Globalization;
using System.Text;
using Erp.Contracts.Formatting;

namespace Erp.Contracts.Sales;

/// <summary>Single place for Sales API URL/query construction so UI pages never build routes or query strings.</summary>
public static class SalesApiRoutes
{
    public const int DefaultGroupingId = 576;
    public const int CustomersActiveState = 2;

    public static string Order(int id) => $"/api/sales/orders/{id}";
    public static string Customers(int state = CustomersActiveState) => $"/api/sales/customers?state={state.ToString(CultureInfo.InvariantCulture)}";
    public static string ProductGroups(int groupingId = DefaultGroupingId) => $"/api/sales/product-groups?groupingId={groupingId.ToString(CultureInfo.InvariantCulture)}";
    public static string ProductsInGroup(long groupId, int groupingId = DefaultGroupingId) =>
        $"/api/sales/product-groups/{groupId.ToString(CultureInfo.InvariantCulture)}/products?groupingId={groupingId.ToString(CultureInfo.InvariantCulture)}";
    public const string Configuration = "/api/sales/configuration";
    public const string OrdersBase = "/api/sales/orders";
    public const string FacetsBase = "/api/sales/orders/facets";

    public static string Orders(SalesOrderListRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var sb = new StringBuilder(OrdersBase);
        sb.Append("?page=").Append(request.Page.ToString(CultureInfo.InvariantCulture))
          .Append("&pageSize=").Append(request.PageSize.ToString(CultureInfo.InvariantCulture))
          .Append("&sortBy=").Append(Uri.EscapeDataString(request.SortBy))
          .Append("&descending=").Append(request.Descending ? "true" : "false");
        if (request.CustomerId is { } customer) sb.Append("&customerId=").Append(customer.ToString(CultureInfo.InvariantCulture));
        if (request.HeaderProductGroupId is { } group) sb.Append("&headerProductGroupId=").Append(group.ToString(CultureInfo.InvariantCulture));
        if (!string.IsNullOrWhiteSpace(request.OrderNumber))
            sb.Append("&orderNumber=").Append(Uri.EscapeDataString(ErpTextNormalizer.Normalize(request.OrderNumber)));
        if (request.DateFrom is { } from) sb.Append("&dateFrom=").Append(from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        if (request.DateTo is { } to) sb.Append("&dateTo=").Append(to.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        if (!string.IsNullOrWhiteSpace(request.Filters)) sb.Append("&filters=").Append(Uri.EscapeDataString(request.Filters));
        return sb.ToString();
    }

    public static string Facets(SalesOrderFacetRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var sb = new StringBuilder(FacetsBase);
        sb.Append("?field=").Append(Uri.EscapeDataString(request.Field))
          .Append("&page=").Append(request.Page.ToString(CultureInfo.InvariantCulture))
          .Append("&pageSize=").Append(request.PageSize.ToString(CultureInfo.InvariantCulture));
        if (!string.IsNullOrWhiteSpace(request.Filters)) sb.Append("&filters=").Append(Uri.EscapeDataString(request.Filters));
        if (!string.IsNullOrWhiteSpace(request.Search))
            sb.Append("&search=").Append(Uri.EscapeDataString(ErpTextNormalizer.NormalizeDigits(request.Search).Trim()));
        return sb.ToString();
    }
}
