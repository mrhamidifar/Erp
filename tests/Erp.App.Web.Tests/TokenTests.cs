using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Erp.App.Web.Security;
using Erp.Contracts.Security;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;

namespace Erp.App.Web.Tests;

public sealed class TokenTests
{
    internal static string Ephemeral() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    internal static MemoryBffSessionStore Store() => new(new MemoryCache(new MemoryCacheOptions()), new ConfigurationBuilder().Build());
    internal static BffSession Session() => new(BffSessionId.New(), Guid.NewGuid(), "probe", "کاربر آزمایش", [], Ephemeral(), Ephemeral(), DateTimeOffset.UtcNow.AddMinutes(10), false, 1);

    [Fact]
    public async Task ExplicitRefreshRotatesEvenUnexpiredRejectedToken()
    {
        var store = Store(); var session = Session();
        await store.CreateAsync(session, 1);
        var factory = new Factory();
        var provider = new BffTokenProvider(store, factory);
        var refreshed = await provider.RefreshAsync(session.SessionId);
        Assert.True(session.AccessToken != refreshed!.AccessToken, "A rejected token must rotate.");
        Assert.Equal(1, factory.Refreshes);
    }

    [Fact]
    public async Task ConcurrentRejectedRequestsReuseOneRotation()
    {
        var store = Store(); var session = Session(); await store.CreateAsync(session, 1);
        var factory = new Factory(); var provider = new BffTokenProvider(store, factory);
        await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => provider.RefreshRejectedAsync(session.SessionId, session.AccessToken)));
        Assert.Equal(1, factory.Refreshes);
    }

    [Fact]
    public async Task RemovedSessionCannotAllocateRefreshGate()
    {
        var store = Store(); var session = Session(); await store.CreateAsync(session, 1);
        await store.RemoveAsync(session.SessionId);
        await Assert.ThrowsAsync<BffSessionExpiredException>(() => store.LockAsync(session.SessionId));
    }

    [Fact]
    public async Task PollingReadsDoNotKeepIdleSessionAlive()
    {
        var clock = new Clock();
        var store = new MemoryBffSessionStore(new MemoryCache(new MemoryCacheOptions()), new ConfigurationBuilder().Build(), clock);
        var session = Session(); await store.CreateAsync(session, 1);
        clock.Advance(TimeSpan.FromSeconds(40)); Assert.NotNull(await store.GetAsync(session.SessionId));
        clock.Advance(TimeSpan.FromSeconds(21)); Assert.True(await store.GetAsync(session.SessionId) is null, "Idle session must expire.");
    }

    [Fact]
    public async Task ExplicitActivityExtendsIdleDeadline()
    {
        var clock = new Clock(); var store = new MemoryBffSessionStore(new MemoryCache(new MemoryCacheOptions()), new ConfigurationBuilder().Build(), clock);
        var session = Session(); await store.CreateAsync(session, 1);
        clock.Advance(TimeSpan.FromSeconds(40));
        var method = typeof(IBffSessionStore).GetMethod("TouchAsync"); Assert.NotNull(method);
        await (Task)method.Invoke(store, [session.SessionId, CancellationToken.None])!;
        clock.Advance(TimeSpan.FromSeconds(40)); Assert.NotNull(await store.GetAsync(session.SessionId));
        clock.Advance(TimeSpan.FromSeconds(21)); Assert.True(await store.GetAsync(session.SessionId) is null);
    }

    [Fact]
    public async Task TokenUpdateCannotResurrectLoggedOutSession()
    {
        var store = Store(); var session = Session(); await store.CreateAsync(session, 1);
        await store.RemoveAsync(session.SessionId);
        await Assert.ThrowsAsync<BffSessionExpiredException>(() => store.SetAsync(session, 1));
        Assert.True(await store.GetAsync(session.SessionId) is null);
    }

    private sealed class Clock : TimeProvider
    {
        private DateTimeOffset now = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => now;
        public void Advance(TimeSpan interval) => now += interval;
    }

    internal sealed class Factory : IHttpClientFactory
    {
        public int Refreshes;
        public HttpClient CreateClient(string name) => new(new Transport(this)) { BaseAddress = new Uri("https://api.test") };
        private sealed class Transport(Factory owner) : HttpMessageHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Interlocked.Increment(ref owner.Refreshes);
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new LoginResponse(Ephemeral(), Ephemeral(), DateTimeOffset.UtcNow.AddMinutes(10), false)) });
            }
        }
    }
}
