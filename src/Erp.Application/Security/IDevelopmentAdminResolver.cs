using Erp.Contracts.Security;

namespace Erp.Application.Security;

/// <summary>Read-only lookup of the existing bootstrap administrator; never creates an account.</summary>
public interface IDevelopmentAdminResolver
{
    Task<MeResponse?> ResolveAsync(CancellationToken ct = default);
}
