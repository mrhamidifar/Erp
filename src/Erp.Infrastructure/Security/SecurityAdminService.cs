using Erp.Application.Security;
using Erp.Contracts.Security;

namespace Erp.Infrastructure.Security;

/// <summary>
/// Facade for security administration. Each cohesive responsibility lives in its own collaborator:
/// users, roles, permission tree/grants, settings, and audit queries/export.
/// </summary>
public sealed class SecurityAdminService(
    SecurityUserAdmin userAdmin,
    SecurityRoleAdmin roleAdmin,
    SecurityPermissionAdmin permissionAdmin,
    SecuritySettingsAdmin settingsAdmin,
    SecurityAuditAdmin auditAdmin) : ISecurityAdminService
{
    public Task<PagedResult<UserListItem>> ListUsersAsync(string? search, int page, int pageSize, CancellationToken ct = default) =>
        userAdmin.ListAsync(search, page, pageSize, ct);

    public Task<UserListItem> CreateUserAsync(CreateUserRequest request, CancellationToken ct = default) =>
        userAdmin.CreateAsync(request, ct);

    public Task<UserListItem> UpdateUserAsync(int id, UpdateUserRequest request, CancellationToken ct = default) =>
        userAdmin.UpdateAsync(id, request, ct);

    public Task DeleteUserAsync(int id, CancellationToken ct = default) =>
        userAdmin.DeleteAsync(id, ct);

    public Task ResetPasswordAsync(int id, ResetPasswordRequest request, CancellationToken ct = default) =>
        userAdmin.ResetPasswordAsync(id, request, ct);

    public Task<UserListItem> ToggleUserActiveAsync(int id, CancellationToken ct = default) =>
        userAdmin.ToggleActiveAsync(id, ct);

    public Task<IReadOnlyList<RoleListItem>> ListRolesAsync(CancellationToken ct = default) =>
        roleAdmin.ListAsync(ct);

    public Task<RoleListItem> CreateRoleAsync(RoleRequest request, CancellationToken ct = default) =>
        roleAdmin.CreateAsync(request, ct);

    public Task<RoleListItem> UpdateRoleAsync(int id, RoleRequest request, CancellationToken ct = default) =>
        roleAdmin.UpdateAsync(id, request, ct);

    public Task DeleteRoleAsync(int id, CancellationToken ct = default) =>
        roleAdmin.DeleteAsync(id, ct);

    public Task<IReadOnlyList<NodeKindDto>> ListKindsAsync(CancellationToken ct = default) =>
        permissionAdmin.ListKindsAsync(ct);

    public Task<IReadOnlyList<ActionCatalogDto>> ListActionsAsync(CancellationToken ct = default) =>
        permissionAdmin.ListActionsAsync(ct);

    public Task<IReadOnlyList<PermissionNodeDto>> ListNodesAsync(CancellationToken ct = default) =>
        permissionAdmin.ListNodesAsync(ct);

    public Task<PermissionNodeDto> CreateNodeAsync(CreateNodeRequest request, CancellationToken ct = default) =>
        permissionAdmin.CreateNodeAsync(request, ct);

    public Task<PermissionNodeDto> UpdateNodeAsync(int id, UpdateNodeRequest request, CancellationToken ct = default) =>
        permissionAdmin.UpdateNodeAsync(id, request, ct);

    public Task<PermissionNodeDto> MoveNodeAsync(int id, MoveNodeRequest request, CancellationToken ct = default) =>
        permissionAdmin.MoveNodeAsync(id, request, ct);

    public Task DeactivateNodeAsync(int id, CancellationToken ct = default) =>
        permissionAdmin.DeactivateNodeAsync(id, ct);

    public Task<RolePermissionsResponse> GetRolePermissionsAsync(int roleId, CancellationToken ct = default) =>
        permissionAdmin.GetRolePermissionsAsync(roleId, ct);

    public Task<RolePermissionsResponse> SetRolePermissionsAsync(int roleId, UpdateRolePermissionsRequest request, CancellationToken ct = default) =>
        permissionAdmin.SetRolePermissionsAsync(roleId, request, ct);

    public Task<IReadOnlyList<SecuritySettingDto>> ListSettingsAsync(CancellationToken ct = default) =>
        settingsAdmin.ListAsync(ct);

    public Task<SecuritySettingDto> UpdateSettingAsync(string key, UpdateSecuritySettingRequest request, CancellationToken ct = default) =>
        settingsAdmin.UpdateAsync(key, request, ct);

    public Task<PagedResult<LoginAuditDto>> QueryAuditsAsync(AuditQuery query, CancellationToken ct = default) =>
        auditAdmin.QueryAsync(query, ct);

    public Task<string> ExportAuditsCsvAsync(AuditQuery query, CancellationToken ct = default) =>
        auditAdmin.ExportCsvAsync(query, ct);
}
