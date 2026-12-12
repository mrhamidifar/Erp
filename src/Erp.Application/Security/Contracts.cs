using Erp.Domain.Security;
namespace Erp.Application.Security;

public interface IPermissionService
{
    Task<bool> HasAsync(Guid userId, string key, CancellationToken ct = default);
    Task<IReadOnlyList<string>> ListGrantedKeysAsync(Guid userId, CancellationToken ct = default);
    Task<long> GetVersionAsync(CancellationToken ct = default);
}

public interface ISecuritySettings
{
    Task<string> GetAsync(string key, CancellationToken ct = default);
    Task SetAsync(string key, string value, CancellationToken ct = default);
    void Invalidate(string? key = null);
}

public interface IRefreshTokenStore
{
    Task<RefreshToken?> FindAsync(string tokenHash, CancellationToken ct = default);
    Task AddAsync(RefreshToken token, CancellationToken ct = default);
    Task RevokeFamilyAsync(Guid userId, Guid familyId, DateTimeOffset at, CancellationToken ct = default);
}
