using System.Net;
using System.Net.Http.Headers;

namespace Erp.App.Web.Security;

/// <summary>Factory handlers never capture circuit-scoped services. Identity travels on each server request.</summary>
public sealed class BffTokenHandler(BffTokenProvider tokens) : DelegatingHandler
{
    public static readonly HttpRequestOptionsKey<string> SessionKey = new("BffSessionId");

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (!request.Options.TryGetValue(SessionKey, out var sid)) throw new BffSessionExpiredException();
        var session = await tokens.GetValidSessionAsync(sid, cancellationToken);
        using var replay = new HttpRequestMessage(request.Method, request.RequestUri) { Version = request.Version, VersionPolicy = request.VersionPolicy };
        foreach (var header in request.Headers) replay.Headers.TryAddWithoutValidation(header.Key, header.Value);
        if (request.Content is not null)
        {
            replay.Content = new ByteArrayContent(await request.Content.ReadAsByteArrayAsync(cancellationToken));
            foreach (var header in request.Content.Headers) replay.Content.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
        var response = await base.SendAsync(request, cancellationToken);
        if (response.StatusCode != HttpStatusCode.Unauthorized) return response;
        response.Dispose();
        var refreshed = await tokens.RefreshRejectedAsync(sid, session.AccessToken, cancellationToken) ?? throw new BffSessionExpiredException();
        replay.Headers.Authorization = new AuthenticationHeaderValue("Bearer", refreshed.AccessToken);
        return await base.SendAsync(replay, cancellationToken);
    }
}
