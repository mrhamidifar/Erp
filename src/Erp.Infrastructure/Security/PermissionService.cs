using System.Globalization;
using Erp.Application.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Erp.Infrastructure.Security;

public sealed class PermissionService(SecurityDbContext db, IMemoryCache cache) : IPermissionService
{
    private sealed record Snapshot(HashSet<string> Grants, HashSet<string> ActiveKeys);

    public async Task<bool> HasAsync(int userId, string key, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(key) || key.Length > 400 || !key.Split('.').All(Erp.Domain.Security.PermissionKey.IsValidCode))
        {
            return false;
        }

        if (!await db.Users.AsNoTracking().AnyAsync(x => x.Id == userId && x.IsActive, ct))
        {
            return false;
        }

        var snapshot = await GetSnapshotAsync(userId, ct);
        return snapshot.ActiveKeys.Contains(key)
            && snapshot.Grants.Any(grant => key == grant || key.StartsWith(grant + ".", StringComparison.Ordinal));
    }

    public async Task<IReadOnlyList<string>> ListGrantedKeysAsync(int userId, CancellationToken ct = default)
    {
        if (!await db.Users.AsNoTracking().AnyAsync(x => x.Id == userId && x.IsActive, ct))
        {
            return [];
        }

        var snapshot = await GetSnapshotAsync(userId, ct);
        return snapshot.Grants.OrderBy(x => x, StringComparer.Ordinal).ToList();
    }

    public async Task<long> GetVersionAsync(CancellationToken ct = default)
    {
        var value = await db.Settings.AsNoTracking().Where(x => x.Key == "PermissionVersion").Select(x => x.Value).SingleAsync(ct);
        return long.Parse(value, CultureInfo.InvariantCulture);
    }

    private async Task<Snapshot> GetSnapshotAsync(int userId, CancellationToken ct)
    {
        var version = await db.Settings.AsNoTracking().Where(x => x.Key == "PermissionVersion").Select(x => x.Value).SingleAsync(ct);
        var snapshot = await cache.GetOrCreateAsync(("permissions", userId, version), async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);
            var nodes = await db.PermissionNodes.IgnoreQueryFilters().AsNoTracking().ToListAsync(ct);
            var active = nodes.Where(n => n.IsActive && n.DeletedAt == null && !nodes.Any(a => (!a.IsActive || a.DeletedAt != null) && n.Key.StartsWith(a.Key + ".", StringComparison.Ordinal))).ToList();
            var grantedIds = await (from grant in db.RolePermissions.AsNoTracking()
                join role in db.UserRoles.AsNoTracking() on grant.RoleId equals role.RoleId
                join activeRole in db.Roles.AsNoTracking() on role.RoleId equals activeRole.Id
                where role.UserId == userId
                select grant.NodeId).ToListAsync(ct);
            return new Snapshot(
                active.Where(x => grantedIds.Contains(x.Id)).Select(x => x.Key).ToHashSet(StringComparer.Ordinal),
                active.Select(x => x.Key).ToHashSet(StringComparer.Ordinal));
        });
        return snapshot!;
    }
}
