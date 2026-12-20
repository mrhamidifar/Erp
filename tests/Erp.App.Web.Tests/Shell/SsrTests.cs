using System.Net;
using Erp.App.Web.Security;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;

namespace Erp.App.Web.Tests;

public sealed class SsrTests
{
    [Fact]
    public async Task LoginIsStaticAndLogoutGetCannotChangeState()
    {
        await using var factory = new Factory();
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        using var response = await client.GetAsync("/login");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("name=\"__RequestVerificationToken\"", html);
        Assert.DoesNotContain("<!--Blazor:", html);
        using var logout = await client.GetAsync("/account/logout");
        Assert.NotEqual(HttpStatusCode.Redirect, logout.StatusCode);
        using var csrf = await client.PostAsync("/account/logout", new FormUrlEncodedContent([]));
        Assert.Equal(HttpStatusCode.BadRequest, csrf.StatusCode);
    }

    private sealed class Factory : WebApplicationFactory<BffApiClient>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            // The login page is intentionally disabled in the ERP-054 development bypass; test SSR with security enabled.
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["Security:Enabled"] = "true" }));
        }
    }
}
