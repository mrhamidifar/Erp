using Erp.Contracts.Security;

namespace Erp.Application.Security;

public sealed record RequestContext(string? Ip, string? UserAgent, string? DeviceName = null);

public enum LoginStatus
{
    Success,
    InvalidCredentials,
    LockedOut,
    Inactive
}

public sealed record LoginResult(LoginStatus Status, LoginResponse? Response, DateTimeOffset? LockedUntil);

public enum ChangePasswordStatus
{
    Success,
    InvalidCurrentPassword,
    Rejected
}

public sealed record ChangePasswordResult(ChangePasswordStatus Status, IReadOnlyList<string> Errors);

public interface IAuthService
{
    Task<LoginResult> LoginAsync(LoginRequest request, RequestContext context, CancellationToken ct = default);
    Task<LoginResponse?> RefreshAsync(string refreshToken, RequestContext context, CancellationToken ct = default);
    Task<bool> LogoutAsync(int userId, string? refreshToken, CancellationToken ct = default);
    Task LogoutAllAsync(int userId, CancellationToken ct = default);
    Task<ChangePasswordResult> ChangePasswordAsync(int userId, ChangePasswordRequest request, CancellationToken ct = default);
}

public interface IMeService
{
    Task<MeResponse?> GetAsync(int userId, CancellationToken ct = default);
}

public interface ISessionService
{
    Task<IReadOnlyList<SessionResponse>> ListAsync(int userId, string? currentRefreshToken, CancellationToken ct = default);
    Task<bool> RevokeAsync(int userId, int sessionId, CancellationToken ct = default);
    Task RevokeAllAsync(int userId, CancellationToken ct = default);
}

public interface ISecurityAdminService
{
    Task<PagedResult<UserListItem>> ListUsersAsync(string? search, int page, int pageSize, CancellationToken ct = default);
    Task<UserListItem> CreateUserAsync(CreateUserRequest request, CancellationToken ct = default);
    Task<UserListItem> UpdateUserAsync(int id, UpdateUserRequest request, CancellationToken ct = default);
    Task DeleteUserAsync(int id, CancellationToken ct = default);
    Task ResetPasswordAsync(int id, ResetPasswordRequest request, CancellationToken ct = default);
    Task<UserListItem> ToggleUserActiveAsync(int id, CancellationToken ct = default);

    Task<IReadOnlyList<RoleListItem>> ListRolesAsync(CancellationToken ct = default);
    Task<RoleListItem> CreateRoleAsync(RoleRequest request, CancellationToken ct = default);
    Task<RoleListItem> UpdateRoleAsync(int id, RoleRequest request, CancellationToken ct = default);
    Task DeleteRoleAsync(int id, CancellationToken ct = default);

    Task<IReadOnlyList<NodeKindDto>> ListKindsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ActionCatalogDto>> ListActionsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<PermissionNodeDto>> ListNodesAsync(CancellationToken ct = default);
    Task<PermissionNodeDto> CreateNodeAsync(CreateNodeRequest request, CancellationToken ct = default);
    Task<PermissionNodeDto> UpdateNodeAsync(int id, UpdateNodeRequest request, CancellationToken ct = default);
    Task<PermissionNodeDto> MoveNodeAsync(int id, MoveNodeRequest request, CancellationToken ct = default);
    Task DeactivateNodeAsync(int id, CancellationToken ct = default);

    Task<RolePermissionsResponse> GetRolePermissionsAsync(int roleId, CancellationToken ct = default);
    Task<RolePermissionsResponse> SetRolePermissionsAsync(int roleId, UpdateRolePermissionsRequest request, CancellationToken ct = default);

    Task<IReadOnlyList<SecuritySettingDto>> ListSettingsAsync(CancellationToken ct = default);
    Task<SecuritySettingDto> UpdateSettingAsync(string key, UpdateSecuritySettingRequest request, CancellationToken ct = default);

    Task<PagedResult<LoginAuditDto>> QueryAuditsAsync(AuditQuery query, CancellationToken ct = default);
    Task<string> ExportAuditsCsvAsync(AuditQuery query, CancellationToken ct = default);
}
