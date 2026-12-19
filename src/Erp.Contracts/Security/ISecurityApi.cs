using System.Globalization;
using System.Text;

namespace Erp.Contracts.Security;

/// <summary>Server-host API boundary: UI receives DTOs only, never authentication tokens.</summary>
public interface ISecurityApi
{
    Task<T> GetAsync<T>(string path, CancellationToken cancellationToken = default);
    Task SendAsync(HttpMethod method, string path, object? body = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SessionResponse>> SessionsAsync(CancellationToken cancellationToken = default);
    Task<string> ExportAuditAsync(string query, CancellationToken cancellationToken = default);

    // Typed module contract: pages call these methods; URL/query construction lives in SecurityApiRoutes.
    Task<IReadOnlyList<SecuritySettingDto>> GetSettingsAsync(CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<SecuritySettingDto>>("/api/security/settings", cancellationToken);
    Task UpdateSettingAsync(string key, string value, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Put, "/api/security/settings/" + Uri.EscapeDataString(key), new UpdateSecuritySettingRequest(value), cancellationToken);

    Task<IReadOnlyList<RoleListItem>> GetRolesAsync(CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<RoleListItem>>("/api/security/roles", cancellationToken);
    Task CreateRoleAsync(string name, string? description, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, "/api/security/roles", new RoleRequest(name, description), cancellationToken);
    Task UpdateRoleAsync(int id, string name, string? description, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Put, "/api/security/roles/" + id.ToString(CultureInfo.InvariantCulture), new RoleRequest(name, description), cancellationToken);
    Task DeleteRoleAsync(int id, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Delete, "/api/security/roles/" + id.ToString(CultureInfo.InvariantCulture), null, cancellationToken);

    Task<IReadOnlyList<PermissionNodeDto>> GetNodesAsync(CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<PermissionNodeDto>>("/api/security/permissions/nodes", cancellationToken);
    Task<IReadOnlyList<ActionCatalogDto>> GetActionsAsync(CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<ActionCatalogDto>>("/api/security/permissions/actions", cancellationToken);
    Task<IReadOnlyList<NodeKindDto>> GetKindsAsync(CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<NodeKindDto>>("/api/security/permissions/kinds", cancellationToken);
    Task CreateNodeAsync(int? parentId, string code, string title, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, "/api/security/permissions/nodes", new CreateNodeRequest(parentId, code, title), cancellationToken);
    Task UpdateNodeAsync(int id, string code, string title, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Put, "/api/security/permissions/nodes/" + id.ToString(CultureInfo.InvariantCulture), new UpdateNodeRequest(code, title), cancellationToken);
    Task MoveNodeAsync(int id, int? parentId, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, $"/api/security/permissions/nodes/{id.ToString(CultureInfo.InvariantCulture)}/move", new MoveNodeRequest(parentId), cancellationToken);
    Task DeactivateNodeAsync(int id, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Delete, "/api/security/permissions/nodes/" + id.ToString(CultureInfo.InvariantCulture), null, cancellationToken);

    Task<RolePermissionsResponse> GetRolePermissionsAsync(int roleId, CancellationToken cancellationToken = default) =>
        GetAsync<RolePermissionsResponse>($"/api/security/roles/{roleId.ToString(CultureInfo.InvariantCulture)}/permissions", cancellationToken);
    Task SetRolePermissionsAsync(int roleId, IReadOnlyCollection<int> nodeIds, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Put, $"/api/security/roles/{roleId.ToString(CultureInfo.InvariantCulture)}/permissions", new UpdateRolePermissionsRequest(nodeIds.ToArray()), cancellationToken);

    Task<PagedResult<UserListItem>> GetUsersAsync(string? search, int page, int pageSize, CancellationToken cancellationToken = default) =>
        GetAsync<PagedResult<UserListItem>>(SecurityApiRoutes.Users(search, page, pageSize), cancellationToken);
    Task CreateUserAsync(CreateUserRequest request, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, "/api/security/users", request, cancellationToken);
    Task UpdateUserAsync(int id, UpdateUserRequest request, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Put, "/api/security/users/" + id.ToString(CultureInfo.InvariantCulture), request, cancellationToken);
    Task DeleteUserAsync(int id, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Delete, "/api/security/users/" + id.ToString(CultureInfo.InvariantCulture), null, cancellationToken);
    Task ResetUserPasswordAsync(int id, ResetPasswordRequest request, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, $"/api/security/users/{id.ToString(CultureInfo.InvariantCulture)}/reset-password", request, cancellationToken);
    Task ToggleUserActiveAsync(int id, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, $"/api/security/users/{id.ToString(CultureInfo.InvariantCulture)}/toggle-active", null, cancellationToken);

    Task<PagedResult<LoginAuditDto>> GetAuditAsync(AuditQuery query, CancellationToken cancellationToken = default) =>
        GetAsync<PagedResult<LoginAuditDto>>(SecurityApiRoutes.Audit(query, includePaging: true), cancellationToken);
    Task<string> ExportAuditAsync(AuditQuery query, CancellationToken cancellationToken = default) =>
        ExportAuditAsync(SecurityApiRoutes.Audit(query, includePaging: false), cancellationToken);
    Task RevokeSessionAsync(int id, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Delete, $"/api/security/sessions/{id.ToString(CultureInfo.InvariantCulture)}", null, cancellationToken);
    Task LogoutAllAsync(CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, "/api/auth/logout-all", null, cancellationToken);
}

/// <summary>Single place for Security API URL/query construction.</summary>
public static class SecurityApiRoutes
{
    public static string Users(string? search, int page, int pageSize)
    {
        if (page == 1 && string.IsNullOrEmpty(search)) return "/api/security/users";
        return "/api/security/users?page=" + page.ToString(CultureInfo.InvariantCulture)
            + "&pageSize=" + pageSize.ToString(CultureInfo.InvariantCulture)
            + "&search=" + Uri.EscapeDataString(search ?? "");
    }

    public static string Audit(AuditQuery query, bool includePaging)
    {
        ArgumentNullException.ThrowIfNull(query);
        var sb = new StringBuilder("/api/security/audit");
        if (!includePaging) sb.Append("/export");
        sb.Append("?userName=").Append(Uri.EscapeDataString(query.UserName ?? ""));
        if (query.Succeeded is { } succeeded) sb.Append("&succeeded=").Append(succeeded ? "true" : "false");
        if (query.From is { } from) sb.Append("&from=").Append(Uri.EscapeDataString(from.ToString("O", CultureInfo.InvariantCulture)));
        if (query.To is { } to) sb.Append("&to=").Append(Uri.EscapeDataString(to.ToString("O", CultureInfo.InvariantCulture)));
        if (includePaging)
            sb.Append("&page=").Append(query.Page.ToString(CultureInfo.InvariantCulture))
              .Append("&pageSize=").Append(query.PageSize.ToString(CultureInfo.InvariantCulture));
        return sb.ToString();
    }
}
