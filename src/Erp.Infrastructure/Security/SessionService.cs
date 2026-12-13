using Erp.Application.Security;
using Erp.Contracts.Security;
using Microsoft.EntityFrameworkCore;

namespace Erp.Infrastructure.Security;

public sealed class SessionService(SecurityDbContext db, TimeProvider clock) : ISessionService
{
    public async Task<IReadOnlyList<SessionResponse>> ListAsync(int userId, string? currentRefreshToken, CancellationToken ct = default)
    {
        var now = clock.GetUtcNow();
        var currentHash = string.IsNullOrEmpty(currentRefreshToken) ? null : TokenHashing.Hash(currentRefreshToken);
        var sessions = await db.RefreshTokens.AsNoTracking()
            .Where(x => x.UserId == userId && x.RevokedAt == null && x.ExpiresAt > now)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new SessionResponse(x.Id, x.DeviceName, x.UserAgent, x.Ip, x.CreatedAt, x.ExpiresAt, x.AbsoluteExpiresAt, x.TokenHash == currentHash))
            .ToListAsync(ct);
        return sessions;
    }

    public async Task<bool> RevokeAsync(int userId, int sessionId, CancellationToken ct = default)
    {
        var now = clock.GetUtcNow();
        var affected = await db.RefreshTokens
            .Where(x => x.Id == sessionId && x.UserId == userId && x.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.RevokedAt, now).SetProperty(x => x.ModifiedAt, now).SetProperty(x => x.ModifiedBy, db.AuditActorId), ct);
        return affected == 1;
    }

    public async Task RevokeAllAsync(int userId, CancellationToken ct = default)
    {
        var now = clock.GetUtcNow();
        await db.RefreshTokens
            .Where(x => x.UserId == userId && x.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.RevokedAt, now).SetProperty(x => x.ModifiedAt, now).SetProperty(x => x.ModifiedBy, db.AuditActorId), ct);
    }
}
