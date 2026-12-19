using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using Erp.App.Web.Security;
using Erp.Contracts.Security;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Configuration;

namespace Erp.App.Web.Tests;

public sealed class CurrentUserTests
{
    [Fact]
    public async Task SameVersionStillUpdatesForcedPasswordAndSettings()
    {
        var transport = new Factory(); var store = TokenTests.Store(); var session = TokenTests.Session(); await store.CreateAsync(session, 1);
        var context = new BffSessionContext { SessionId = session.SessionId };
        var current = new BffCurrentUser(new AuthState(), new BffApiClient(transport, store, context), context);
        await current.LoadAsync();
        Assert.True(current.HasPermission("security.users.edit")); Assert.False(current.HasPermission("security_other.users"));
        transport.Forced = true; await current.RefreshAsync();
        Assert.True(current.MustChangePassword); Assert.Equal(2, current.IdleTimeoutMinutes);
        transport.Missing = true; await Assert.ThrowsAsync<BffSessionExpiredException>(() => current.RefreshAsync());
    }
    [Fact]
    public async Task BypassLoadsActualProfileWithoutSessionAndDisablesIdleRedirects()
    {
        var config = new Microsoft.Extensions.Configuration.ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["Security:Enabled"] = "false" }).Build();
        var context = new BffSessionContext();
        var current = new BffCurrentUser(new AuthState(), new BffApiClient(new Factory { Forced = true }, TokenTests.Store(), context, config), context, config);
        await current.LoadAsync();
        Assert.Equal(1, current.UserId);
        Assert.Null(context.SessionId);
        Assert.False(current.MustChangePassword);
        Assert.Equal(0, current.IdleTimeoutMinutes);
        Assert.True(current.HasPermission("ungranted.module"));
    }

    private sealed class AuthState : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync() => Task.FromResult(new AuthenticationState(new ClaimsPrincipal()));
    }
    private sealed class Factory : IHttpClientFactory
    {
        public bool Forced, Missing;
        public HttpClient CreateClient(string name) => new(new Transport(this)) { BaseAddress = new Uri("https://api.test") };
        private sealed class Transport(Factory owner) : HttpMessageHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => Task.FromResult(new HttpResponseMessage(owner.Missing ? HttpStatusCode.Unauthorized : HttpStatusCode.OK) { Content = JsonContent.Create(new MeResponse(1, "probe", "آزمایش", [], ["security"], 1, owner.Forced, owner.Forced ? 2 : 1, 15)) });
        }
    }
}
