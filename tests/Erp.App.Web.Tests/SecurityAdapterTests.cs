using System.Net;
using System.Net.Http.Json;
using Erp.App.Web.Security;
using Erp.Contracts.Security;
namespace Erp.App.Web.Tests;
public sealed class SecurityAdapterTests
{
    [Fact]
    public async Task AdapterUsesBffAndDoesNotDeserializeNoContent()
    {
        var transport = new Factory(); var store = TokenTests.Store(); var session = TokenTests.Session(); await store.CreateAsync(session,1);
        var api = new BffApiClient(transport,store,new BffSessionContext { SessionId = session.SessionId });
        var type = typeof(BffApiClient).Assembly.GetType("Erp.App.Web.Security.BffSecurityApi"); Assert.NotNull(type);
        var adapter = (ISecurityApi)Activator.CreateInstance(type,api)!;
        await adapter.SendAsync(HttpMethod.Delete,"/api/security/roles/" + Guid.NewGuid());
        Assert.Equal("Api",transport.Name); Assert.True(transport.HasSid);
    }
    private sealed class Factory : IHttpClientFactory
    {
        public string? Name; public bool HasSid;
        public HttpClient CreateClient(string name) { Name = name; return new(new Handler(this)) { BaseAddress = new Uri("https://api.test") }; }
        private sealed class Handler(Factory factory) : HttpMessageHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken cancellationToken) { factory.HasSid = request.Options.TryGetValue(BffTokenHandler.SessionKey,out _); return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent)); }
        }
    }
}
