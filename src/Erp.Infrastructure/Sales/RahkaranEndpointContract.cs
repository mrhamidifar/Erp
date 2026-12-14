using System.Text.Json;
using Erp.Application.Sales;
using Erp.Contracts.Sales;

namespace Erp.Infrastructure.Sales;

public sealed class RahkaranEndpointContract : IRahkaranEndpointContract
{
    public HttpRequestMessage Customers(int state) => new(HttpMethod.Get, $"api/customers?state={state}");
    public HttpRequestMessage ProductGroups(int groupingId) => new(HttpMethod.Get, $"api/sales/product-groups?groupingId={groupingId}");
    public HttpRequestMessage Products(long groupId, int groupingId) => new(HttpMethod.Get, $"api/sales/product-groups/{groupId}/products?groupingId={groupingId}");
    public HttpRequestMessage Units() => new(HttpMethod.Get, "api/units");
    public async Task<IReadOnlyList<SalesLookup>> ReadAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        if (document.RootElement.ValueKind != JsonValueKind.Array) throw new SalesUnavailableException("Rahkaran response must be a root array.");
        var uri = response.RequestMessage?.RequestUri ?? throw new SalesUnavailableException("Missing Rahkaran request URI.");
        var path = uri.IsAbsoluteUri ? uri.AbsolutePath : "/" + uri.OriginalString.Split('?')[0];
        return path.EndsWith("/customers", StringComparison.OrdinalIgnoreCase)
            ? document.RootElement.EnumerateArray().Select(x => new SalesLookup(x.GetProperty("id").GetInt64(), x.GetProperty("customerName").GetString() ?? "", x.GetProperty("number").GetString())).ToList()
            : path.EndsWith("/units", StringComparison.OrdinalIgnoreCase)
                ? document.RootElement.EnumerateArray().Select(x => new SalesLookup(x.GetProperty("unitId").GetInt64(), x.GetProperty("name").GetString() ?? "")).ToList()
                : document.RootElement.EnumerateArray().Select(x => new SalesLookup(x.GetProperty("entityGroupId").GetInt64(), x.GetProperty("name").GetString() ?? "", x.GetProperty("code").GetString())).ToList();
    }
    public async Task<IReadOnlyList<SalesProductLookup>> ReadProductsAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        if (document.RootElement.ValueKind != JsonValueKind.Array) throw new SalesUnavailableException("Rahkaran response must be a root array.");
        return document.RootElement.EnumerateArray().Select(x => new SalesProductLookup(
            x.GetProperty("productId").GetInt64(), x.GetProperty("name").GetString() ?? "", x.GetProperty("number").GetString(),
            x.GetProperty("unitId").GetInt64(), x.GetProperty("unitName").GetString() ?? "")).ToList();
    }
}