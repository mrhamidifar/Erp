using Erp.Application.Sales;
using Erp.Infrastructure.Sales;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;

namespace Erp.Infrastructure.Tests;

public sealed class RahkaranGatewayTests
{
    [Fact]
    public async Task Repeated_lookup_uses_cache_and_sends_api_key()
    {
        var handler = new Handler();
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Rahkaran:ApiKey"] = "test-only-key", ["Rahkaran:BaseUrl"] = "http://example.test/sgwebapi", ["Rahkaran:LookupCacheTtlSeconds"] = "30" }).Build();
        var gateway = new RahkaranHttpGateway(new HttpClient(handler), new MemoryCache(new MemoryCacheOptions()), config, new RahkaranEndpointContract());
        Assert.Single(await gateway.GetCustomersAsync(2));
        Assert.Single(await gateway.GetCustomersAsync(2));
        Assert.Equal(1, handler.Count);
    }
    private sealed class Handler : HttpMessageHandler
    {
        public int Count { get; private set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Count++;
            Assert.Equal("test-only-key", Assert.Single(request.Headers.GetValues("X-Api-Key")));
            Assert.Equal("/sgwebapi/api/customers?state=2", request.RequestUri!.PathAndQuery);
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK) { RequestMessage = request, Content = new StringContent("[{\"id\":12,\"number\":\"C12\",\"customerName\":\"Customer\"}]") });
        }
    }

    [Theory]
    [InlineData("customers", "[{\"id\":12,\"number\":\"C12\",\"customerName\":\"Customer\",\"displayName\":\"Separate\"}]", 12, "Customer", "C12")]
    [InlineData("groups", "[{\"entityGroupId\":8,\"code\":\"G8\",\"name\":\"Group\"}]", 8, "Group", "G8")]
    [InlineData("units", "[{\"unitId\":2,\"name\":\"کیلوگرم\",\"abbreviatedName\":\"\"}]", 2, "کیلوگرم", null)]
    public async Task Captured_field_shapes_map_exactly(string kind, string json, long id, string title, string? code)
    {
        var contract = new RahkaranEndpointContract();
        using var request = kind switch
        {
            "customers" => contract.Customers(2),
            "groups" => contract.ProductGroups(576),
            "units" => contract.Units(),
            _ => contract.Products(8, 576)
        };
        using var response = new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new StringContent(json), RequestMessage = request };
        var row = Assert.Single(await contract.ReadAsync(response, default));
        Assert.Equal(id, row.Id); Assert.Equal(title, row.Title); Assert.Equal(code, row.Code);
    }

    [Fact]
    public async Task Product_captured_shape_carries_unit()
    {
        var contract = new RahkaranEndpointContract();
        using var request = contract.Products(8, 576);
        using var response = new HttpResponseMessage(System.Net.HttpStatusCode.OK)
        {
            Content = new StringContent("[{\"productId\":41,\"number\":\"P41\",\"name\":\"Product\",\"unitId\":2,\"unitName\":\"کیلوگرم\"}]"),
            RequestMessage = request
        };
        var row = Assert.Single(await contract.ReadProductsAsync(response, default));
        Assert.Equal(41, row.Id); Assert.Equal("Product", row.Title); Assert.Equal("P41", row.Code);
        Assert.Equal(2, row.UnitId); Assert.Equal("کیلوگرم", row.UnitName);
    }

    [Fact]
    public async Task Missing_contract_fails_closed_without_network()
    {
        var gateway = new RahkaranHttpGateway(new HttpClient(), new MemoryCache(new MemoryCacheOptions()), new ConfigurationBuilder().Build());
        var error = await Assert.ThrowsAsync<SalesUnavailableException>(() => gateway.GetCustomersAsync(0));
        Assert.Contains("contract", error.Message, StringComparison.OrdinalIgnoreCase);
    }
}
