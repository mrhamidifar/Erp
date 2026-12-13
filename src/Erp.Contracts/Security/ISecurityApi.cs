namespace Erp.Contracts.Security;

/// <summary>Server-host API boundary: UI receives DTOs only, never authentication tokens.</summary>
public interface ISecurityApi
{
    Task<T> GetAsync<T>(string path, CancellationToken cancellationToken = default);
    Task SendAsync(HttpMethod method, string path, object? body = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SessionResponse>> SessionsAsync(CancellationToken cancellationToken = default);
    Task<string> ExportAuditAsync(string query, CancellationToken cancellationToken = default);
}
