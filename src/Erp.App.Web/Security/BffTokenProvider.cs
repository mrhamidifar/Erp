using System.Net;
using System.Net.Http.Json;
using Erp.Contracts.Security;

namespace Erp.App.Web.Security;

/// <summary>Raised when the server-side session is gone or its refresh token can no longer be used.</summary>
public sealed class BffSessionExpiredException : Exception
{
    public BffSessionExpiredException() : base("The browser session has expired.") { }
}

/// <summary>
/// Keeps the access token of one server-side session fresh. One refresh at a time per session;
/// concurrent callers reuse the refreshed token instead of burning a rotated refresh token.
/// </summary>
public sealed class BffTokenProvider(IBffSessionStore store, IHttpClientFactory httpClientFactory)
{
    public const string SessionIdClaim = "sid";
    private static readonly TimeSpan RefreshMargin = TimeSpan.FromSeconds(30);

    public Task<BffSession?> GetSessionAsync(string sessionId, CancellationToken cancellationToken = default) =>
        store.GetAsync(sessionId, cancellationToken);

    public async Task<BffSession> GetValidSessionAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        var session = await store.GetAsync(sessionId, cancellationToken) ?? throw new BffSessionExpiredException();
        if (session.AccessTokenExpiresAt > DateTimeOffset.UtcNow.Add(RefreshMargin))
        {
            return session;
        }

        return await RefreshRejectedAsync(sessionId, session.AccessToken, cancellationToken) ?? throw new BffSessionExpiredException();
    }

    public async Task<BffSession?> RefreshAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        var observed = await store.GetAsync(sessionId, cancellationToken);
        return observed is null ? null : await RefreshRejectedAsync(sessionId, observed.AccessToken, cancellationToken);
    }

    public async Task<BffSession?> RefreshRejectedAsync(string sessionId, string rejectedToken, CancellationToken cancellationToken = default)
    {
        using var gate = await store.LockAsync(sessionId, cancellationToken);
        var session = await store.GetAsync(sessionId, cancellationToken);
        if (session is null)
        {
            return null;
        }

        if (session.AccessToken != rejectedToken)
        {
            return session;
        }

        var direct = httpClientFactory.CreateClient(BffHttpClients.Direct);
        using var response = await direct.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(session.RefreshToken), cancellationToken);
        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            await store.RemoveAsync(sessionId, cancellationToken);
            return null;
        }

        response.EnsureSuccessStatusCode();
        var tokens = await response.Content.ReadFromJsonAsync<LoginResponse>(cancellationToken);
        if (tokens is null || string.IsNullOrEmpty(tokens.AccessToken) || string.IsNullOrEmpty(tokens.RefreshToken))
        {
            await store.RemoveAsync(sessionId, cancellationToken);
            return null;
        }

        var updated = session with
        {
            AccessToken = tokens.AccessToken,
            RefreshToken = tokens.RefreshToken,
            AccessTokenExpiresAt = tokens.ExpiresAt,
            MustChangePassword = tokens.MustChangePassword
        };
        await store.SetAsync(updated, updated.IdleTimeoutMinutes, cancellationToken);
        return updated;
    }
}

public static class BffHttpClients
{
    public const string Api = "Api";
    public const string Direct = "ApiDirect";
}

/// <summary>Per-circuit handle to the session id. Populated from the cookie principal at shell start.</summary>
public sealed class BffSessionContext
{
    public string? SessionId { get; set; }
}
