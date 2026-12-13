using Erp.Contracts.Security;
namespace Erp.App.Web.Security;
public sealed class BffSecurityApi(BffApiClient api) : ISecurityApi
{
    public async Task<T> GetAsync<T>(string path, CancellationToken cancellationToken = default)
    {
        var result = await api.GetAsync<T>(path,cancellationToken);
        if (!result.Success || result.Value is null) throw Failure(result.StatusCode,result.ErrorCode);
        return result.Value;
    }
    public async Task SendAsync(HttpMethod method,string path,object? body = null,CancellationToken cancellationToken = default)
    {
        var result = await api.SendAsync(method,path,body,cancellationToken);
        if (!result.Success) throw Failure(result.StatusCode,result.ErrorCode);
    }
    public async Task<IReadOnlyList<SessionResponse>> SessionsAsync(CancellationToken cancellationToken = default)
    {
        var result = await api.GetWithRefreshTokenAsync<List<SessionResponse>>("/api/security/sessions",cancellationToken);
        if (!result.Success || result.Value is null) throw Failure(result.StatusCode,result.ErrorCode);
        return result.Value;
    }
    public Task<string> ExportAuditAsync(string query,CancellationToken cancellationToken = default) => api.GetTextAsync("/api/security/audit/export" + query,cancellationToken);
    private static Exception Failure(int status,string? code) => new InvalidOperationException($"درخواست انجام نشد ({status} / {code ?? "api_error"}).");
}
