using Erp.Application.Security;
using Erp.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Erp.Infrastructure.Security;

public sealed class SecuritySettings(SecurityDbContext db, IMemoryCache cache) : ISecuritySettings
{
    private static string CacheKey(string key) => "security-setting:" + key;
    public async Task<string> GetAsync(string key, CancellationToken ct = default)
    {
        if (key == "PermissionVersion") return await db.Settings.AsNoTracking().Where(x => x.Key == key).Select(x => x.Value).SingleAsync(ct);
        return (await cache.GetOrCreateAsync(CacheKey(key), async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1);
            return await db.Settings.AsNoTracking().Where(x => x.Key == key).Select(x => x.Value).SingleAsync(ct);
        }))!;
    }
    public async Task SetAsync(string key, string value, CancellationToken ct = default)
    {
        if (key == "PermissionVersion") throw new ArgumentException("PermissionVersion is managed atomically by security persistence.");
        if (!int.TryParse(value, out var number) || number <= 0) throw new ArgumentException("Security settings must be positive integers.");
        var setting = await db.Settings.SingleAsync(x => x.Key == key, ct);
        setting.Value = value;
        await db.SaveChangesAsync(ct);
        Invalidate(key);
    }
    public void Invalidate(string? key = null)
    {
        if (key is not null) cache.Remove(CacheKey(key));
        else foreach (var name in new[] { "AccessTokenMinutes", "RefreshSlidingHours", "RefreshAbsoluteDays", "LockoutAttempts", "LockoutMinutes", "IdleTimeoutMinutes", "PasswordMinLength" }) cache.Remove(CacheKey(name));
    }
}

public sealed class PermissionNodeStore(SecurityDbContext db) : IPermissionNodeStore
{
    public async Task<IReadOnlyList<PermissionNode>> LoadAsync(CancellationToken ct) => await db.PermissionNodes.ToListAsync(ct);
    public Task<bool> IsActionAsync(string code, CancellationToken ct) => db.Actions.AnyAsync(x => x.Code == code, ct);
    public void Add(PermissionNode node) => db.PermissionNodes.Add(node);
    public async Task SaveAsync(CancellationToken ct) => await db.SaveChangesAsync(ct);
    public async Task ExecuteAsync(Func<CancellationToken, Task> operation, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is not null) throw new InvalidOperationException("Permission mutation requires an owned transaction.");
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        try { await operation(ct); await transaction.CommitAsync(ct); }
        catch { await transaction.RollbackAsync(ct); db.ChangeTracker.Clear(); throw; }
    }
}

public sealed class RefreshTokenStore(SecurityDbContext db) : IRefreshTokenStore
{
    public Task<RefreshToken?> FindAsync(string tokenHash, CancellationToken ct = default) => db.RefreshTokens.AsNoTracking().SingleOrDefaultAsync(x => x.TokenHash == tokenHash, ct);
    public async Task AddAsync(RefreshToken token, CancellationToken ct = default)
    {
        if (token.ExpiresAt > token.AbsoluteExpiresAt || token.ExpiresAt <= token.CreatedAt) throw new ArgumentException("Invalid refresh lifetime.");
        db.RefreshTokens.Add(token); await db.SaveChangesAsync(ct);
    }
    public async Task RevokeFamilyAsync(int userId, Guid familyId, DateTimeOffset at, CancellationToken ct = default)
    {
        await db.RefreshTokens.Where(x => x.UserId == userId && x.FamilyId == familyId && x.RevokedAt == null).ExecuteUpdateAsync(s => s.SetProperty(x => x.RevokedAt, at).SetProperty(x => x.ModifiedAt, at).SetProperty(x => x.ModifiedBy, db.AuditActorId), ct);
    }
}
