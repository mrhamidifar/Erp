using System.Security.Cryptography;
using Microsoft.Extensions.Caching.Memory;

namespace Erp.App.Web.Security;

/// <summary>
/// Phase 1 server-side session store. The browser holds only the session id; access and
/// refresh tokens stay in this store. Sliding expiration equals the configured idle timeout.
/// A future distributed implementation (SQL) can replace this behind the same interface.
/// </summary>
public interface IBffSessionStore
{
    int DefaultIdleTimeoutMinutes { get; }

    Task<BffSession?> GetAsync(string sessionId, CancellationToken cancellationToken = default);

    Task SetAsync(BffSession session, int idleTimeoutMinutes, CancellationToken cancellationToken = default);

    Task<BffSession?> CreateAsync(BffSession session, int idleTimeoutMinutes, CancellationToken cancellationToken = default);

    Task RemoveAsync(string sessionId, CancellationToken cancellationToken = default);
    Task TouchAsync(string sessionId, CancellationToken cancellationToken = default);

    /// <summary>Serialises token refresh for one session so concurrent requests cannot burn a rotating refresh token.</summary>
    Task<IDisposable> LockAsync(string sessionId, CancellationToken cancellationToken = default);
}

public static class BffSessionId
{
    public static string New() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
        .TrimEnd('=').Replace('+', '-').Replace('/', '_');
}

public sealed class MemoryBffSessionStore(IMemoryCache cache, IConfiguration configuration, TimeProvider? timeProvider = null) : IBffSessionStore
{
    private readonly object sync = new();
    public TimeProvider Clock { get; } = timeProvider ?? TimeProvider.System;
    private static readonly TimeSpan AbsoluteLifetime = TimeSpan.FromDays(7);


    public int DefaultIdleTimeoutMinutes { get; } =
        Math.Clamp(configuration.GetValue("Bff:IdleTimeoutMinutes", 30), 1, 24 * 60);

    public Task<BffSession?> GetAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        cache.TryGetValue(Key(sessionId), out BffSession? session);
        if (session is not null && Clock.GetUtcNow() - session.LastActivity >= TimeSpan.FromMinutes(session.IdleTimeoutMinutes))
        {
            cache.Remove(Key(sessionId));
            session = null;
        }
        return Task.FromResult(session);
    }

    public Task SetAsync(BffSession session, int idleTimeoutMinutes, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (sync)
        {
            if (!cache.TryGetValue(Key(session.SessionId), out BffSession? existing) || existing is null)
                throw new BffSessionExpiredException();
            cache.Set(Key(session.SessionId), session, EntryOptions(idleTimeoutMinutes));
        }
        return Task.CompletedTask;
    }

    public Task<BffSession?> CreateAsync(BffSession session, int idleTimeoutMinutes, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        session.LastActivity = Clock.GetUtcNow();
        cache.Set(Key(session.SessionId), session, EntryOptions(idleTimeoutMinutes));
        return Task.FromResult<BffSession?>(session);
    }

    public Task RemoveAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (sync) cache.Remove(Key(sessionId));
        return Task.CompletedTask;
    }

    public async Task TouchAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        var session = await GetAsync(sessionId, cancellationToken) ?? throw new BffSessionExpiredException();
        session.LastActivity = Clock.GetUtcNow();
        await SetAsync(session, session.IdleTimeoutMinutes, cancellationToken);
    }

    public async Task<IDisposable> LockAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        var session = await GetAsync(sessionId, cancellationToken) ?? throw new BffSessionExpiredException();
        var gate = session.RefreshGate;
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        return new Releaser(gate);
    }

    private static MemoryCacheEntryOptions EntryOptions(int idleTimeoutMinutes) => new()
    {
        SlidingExpiration = TimeSpan.FromMinutes(Math.Clamp(idleTimeoutMinutes, 1, 24 * 60)),
        AbsoluteExpirationRelativeToNow = AbsoluteLifetime,
        Priority = CacheItemPriority.High
    };

    private static string Key(string sessionId) => "bff-session:" + sessionId;

    private sealed class Releaser(SemaphoreSlim gate) : IDisposable
    {
        private int released;
        public void Dispose()
        {
            if (Interlocked.Exchange(ref released, 1) == 0)
            {
                gate.Release();
            }
        }
    }
}
