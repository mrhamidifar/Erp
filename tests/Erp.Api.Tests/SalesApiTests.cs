using System.Net;
namespace Erp.Api.Tests;

[Collection("API configuration")]
public sealed class SalesApiTests
{
    [Fact]
    public async Task Missing_sales_connection_is_explicit_unavailable_in_bypass()
    {
        await using var factory = new ErpApiFactory(omitJwtConfiguration: true) { SecurityEnabled = false };
        using var client = await factory.CreateApiClientAsync();
        var response = await client.GetAsync("/api/sales/configuration");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Contains("sales_unavailable", await response.Content.ReadAsStringAsync());
    }
}
