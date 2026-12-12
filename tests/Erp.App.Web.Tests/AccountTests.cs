using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using Erp.App.Web.Security;
using Erp.Contracts.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erp.App.Web.Tests;

public sealed class AccountTests
{
    [Fact]
    public async Task LoginTicketContainsOnlySidAndUsesMeIdleSetting()
    {
        var capture = new CaptureAuthentication();
        var services = new ServiceCollection().AddSingleton<IAuthenticationService>(capture).BuildServiceProvider();
        var http = new DefaultHttpContext { RequestServices = services };
        var store = TokenTests.Store();
        var account = new BffAccountService(new LoginFactory(), store, NullLogger<BffAccountService>.Instance);
        var result = await account.SignInAsync(http, "probe", TokenTests.Ephemeral(), null, default);
        Assert.True(result.Success);
        var claim = Assert.Single(capture.Principal!.Claims);
        Assert.Equal("sid", claim.Type);
        var session = await store.GetAsync(claim.Value);
        Assert.Equal(1, session!.IdleTimeoutMinutes);
    }

    [Fact]
    public async Task LoginFailsClosedWhenMeCannotBeLoaded()
    {
        var capture = new CaptureAuthentication();
        var http = new DefaultHttpContext { RequestServices = new ServiceCollection().AddSingleton<IAuthenticationService>(capture).BuildServiceProvider() };
        var account = new BffAccountService(new LoginFactory { MissingMe = true }, TokenTests.Store(), NullLogger<BffAccountService>.Instance);
        var outcome = await account.SignInAsync(http, "probe", TokenTests.Ephemeral(), null, default);
        Assert.False(outcome.Success); Assert.Null(capture.Principal);
    }

    [Fact]
    public async Task PasswordChangeUsesAuthenticatedNamedClientWithExplicitSession()
    {
        var capture = new LoginFactory(); var store = TokenTests.Store(); var session = TokenTests.Session(); await store.CreateAsync(session, 1);
        var http = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sid", session.SessionId)], "test")) };
        var account = new BffAccountService(capture, store, NullLogger<BffAccountService>.Instance);
        await account.ChangePasswordAsync(http, TokenTests.Ephemeral(), TokenTests.Ephemeral(), default);
        Assert.Equal(BffHttpClients.Api, capture.LastName);
        Assert.True(capture.LastSid == session.SessionId);
    }

    private sealed class CaptureAuthentication : IAuthenticationService
    {
        public ClaimsPrincipal? Principal;
        public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string? scheme) => Task.FromResult(AuthenticateResult.NoResult());
        public Task ChallengeAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;
        public Task ForbidAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;
        public Task SignInAsync(HttpContext context, string? scheme, ClaimsPrincipal principal, AuthenticationProperties? properties) { Principal = principal; return Task.CompletedTask; }
        public Task SignOutAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;
    }
    private sealed class LoginFactory : IHttpClientFactory
    {
        public bool MissingMe;
        public string? LastName, LastSid;
        public HttpClient CreateClient(string name) { LastName = name; return new(new Transport(this)) { BaseAddress = new Uri("https://api.test") }; }
        private sealed class Transport(LoginFactory owner) : HttpMessageHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) { request.Options.TryGetValue(BffTokenHandler.SessionKey, out owner.LastSid); return Task.FromResult(new HttpResponseMessage(owner.MissingMe && request.RequestUri!.AbsolutePath == "/api/me" ? HttpStatusCode.Unauthorized : HttpStatusCode.OK)
            {
                Content = request.RequestUri!.AbsolutePath == "/api/me"
                    ? JsonContent.Create(new MeResponse(Guid.NewGuid(), "probe", "کاربر آزمایش", [], [], 1, false, 1, 15))
                    : JsonContent.Create(new LoginResponse(TokenTests.Ephemeral(), TokenTests.Ephemeral(), DateTimeOffset.UtcNow.AddMinutes(10), false))
            }); }
        }
    }
}
