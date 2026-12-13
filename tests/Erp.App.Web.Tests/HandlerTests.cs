using System.Net;
using System.Net.Http.Headers;
using Erp.App.Web.Security;

namespace Erp.App.Web.Tests;

public sealed class HandlerTests
{
    [Fact]
    public async Task RejectedTokenGetsExactlyOneRefreshAndOneReplay()
    {
        var store = TokenTests.Store(); var session = TokenTests.Session();
        await store.CreateAsync(session, 1);
        var factory = new TokenTests.Factory();
        var type = typeof(BffApiClient).Assembly.GetType("Erp.App.Web.Security.BffTokenHandler");
        Assert.NotNull(type);
        var handler = (DelegatingHandler)Activator.CreateInstance(type, new BffTokenProvider(store, factory))!;
        var transport = new RejectingTransport(); handler.InnerHandler = transport;
        using var client = new HttpClient(handler) { BaseAddress = new Uri("https://api.test") };
        using var request = new HttpRequestMessage(HttpMethod.Post, "/protected") { Content = new StringContent("payload") };
        request.Options.Set(new HttpRequestOptionsKey<string>("BffSessionId"), session.SessionId);
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(2, transport.Calls);
        Assert.Equal(1, factory.Refreshes);
        Assert.Equal(new[] { "payload", "payload" }, transport.Bodies);
        Assert.True(transport.Tokens[0] != transport.Tokens[1], "Replay must carry rotated token.");
    }

    [Fact]
    public async Task SharedFactoryHandlerKeepsTwoSessionIdentitiesSeparate()
    {
        var store = TokenTests.Store(); var first = TokenTests.Session(); var second = TokenTests.Session();
        await store.CreateAsync(first, 1); await store.CreateAsync(second, 1);
        var transport = new AcceptingTransport();
        using var client = new HttpClient(new BffTokenHandler(new BffTokenProvider(store, new TokenTests.Factory())) { InnerHandler = transport }) { BaseAddress = new Uri("https://api.test") };
        async Task Send(BffSession session)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/protected"); request.Options.Set(BffTokenHandler.SessionKey, session.SessionId);
            using var response = await client.SendAsync(request); Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
        await Task.WhenAll(Send(first), Send(second));
        Assert.True(transport.Tokens.Contains(first.AccessToken) && transport.Tokens.Contains(second.AccessToken), "Request identity must not leak between sessions.");
    }

    private sealed class AcceptingTransport : HttpMessageHandler
    {
        public System.Collections.Concurrent.ConcurrentBag<string> Tokens { get; } = [];
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        { Tokens.Add(request.Headers.Authorization!.Parameter!); return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)); }
    }

    private sealed class RejectingTransport : HttpMessageHandler
    {
        public int Calls;
        public List<string> Bodies { get; } = [];
        public List<string?> Tokens { get; } = [];
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
            Tokens.Add(request.Headers.Authorization?.Parameter);
            Bodies.Add(await request.Content!.ReadAsStringAsync(cancellationToken));
            return new(HttpStatusCode.Unauthorized);
        }
    }
}
