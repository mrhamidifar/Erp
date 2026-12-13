using System.Net;
using System.Net.Http.Json;
using Erp.App.Web.Security;
using Erp.Contracts.Security;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Erp.App.Web.Tests;

public sealed class DevelopmentBypassTests
{
    [Theory]
    [InlineData(false, HttpStatusCode.OK)]
    [InlineData(true, HttpStatusCode.Redirect)]
    public async Task ShellRequiresSessionOnlyWhenEnabled(bool enabled, HttpStatusCode expected)
    {
        await using var factory = new Factory(enabled);
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        using var response = await client.GetAsync("/");
        Assert.Equal(expected, response.StatusCode);
        if (!enabled)
        {
            var html = await response.Content.ReadAsStringAsync();
            Assert.Contains("Existing database admin", html);
            Assert.DoesNotContain("/change-password", response.Headers.Location?.ToString() ?? "");
            Assert.DoesNotContain("security-users", html);
        }
    }

    private sealed class Factory(bool enabled) : WebApplicationFactory<BffApiClient>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?> { ["Security:Enabled"] = enabled.ToString() }));
            builder.ConfigureTestServices(services =>
            {
                services.AddHttpClient(BffHttpClients.Direct).ConfigurePrimaryHttpMessageHandler(() => new Transport());
            });
        }
    }
    private sealed class Transport : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.Null(request.Headers.Authorization);
            Assert.Equal("/api/me", request.RequestUri!.AbsolutePath);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new MeResponse(73, "existing-admin", "Existing database admin", ["administrator"], [], 1, true, 30, 15)) });
        }
    }
}
