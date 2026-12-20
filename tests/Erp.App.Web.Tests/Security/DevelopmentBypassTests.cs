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
            Assert.Contains("Development administrator", html);
            Assert.DoesNotContain("/change-password", response.Headers.Location?.ToString() ?? "");
            Assert.DoesNotContain("security-users", html);
        }
    }


    [Theory]
    [InlineData("/w/sales-order-list")]
    [InlineData("/w/sales-order")]
    public async Task DisabledSecurityServesDeepLinksWithoutSession(string path)
    {
        await using var factory = new Factory(false);
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        using var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("Development administrator", html);
        Assert.DoesNotContain("name=\"password\"", html);
    }

    [Fact]
    public async Task LoginRedirectsToShellWhenDisabledButRemainsSecureFormWhenEnabled()
    {
        await using (var disabled = new Factory(false))
        {
            using var client = disabled.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
            using var response = await client.GetAsync("/login?returnUrl=%2Fw%2Fsales-order-list");
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Equal("/", response.Headers.Location?.ToString());
            using var posted = await client.PostAsync("/account/login", new FormUrlEncodedContent([]));
            Assert.Equal(HttpStatusCode.Redirect, posted.StatusCode);
            Assert.Equal("/", posted.Headers.Location?.ToString());
        }

        await using (var enabled = new Factory(true))
        {
            using var client = enabled.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
            using var response = await client.GetAsync("/login");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var html = await response.Content.ReadAsStringAsync();
            Assert.Contains("name=\"password\"", html);
            Assert.Contains("name=\"userName\"", html);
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
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new MeResponse(1, "development", "Development administrator", ["administrator"], [], 0, false, 0, 0)) });
        }
    }
}
