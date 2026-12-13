namespace Erp.Contracts.Security;

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int Total);

public sealed record UserListItem(
    int Id,
    string UserName,
    string DisplayName,
    bool IsActive,
    bool MustChangePassword,
    IReadOnlyList<string> Roles);

public sealed record CreateUserRequest(
    string UserName,
    string DisplayName,
    string Password,
    IReadOnlyList<int> RoleIds,
    bool MustChangePassword);

public sealed record UpdateUserRequest(string DisplayName, bool IsActive, IReadOnlyList<int> RoleIds);

public sealed record ResetPasswordRequest(string NewPassword, bool MustChangePassword);

public sealed record RoleListItem(int Id, string Name, string? Description, int UserCount, int PermissionCount);

public sealed record RoleRequest(string Name, string? Description);

public sealed record NodeKindDto(int Id, string Code, string Title, int Depth);
public sealed record ActionCatalogDto(int Id, string Code, string Title, int SortOrder);

public sealed record PermissionNodeDto(
    int Id,
    int? ParentId,
    int NodeKindId,
    string KindCode,
    string Code,
    string Title,
    int SortOrder,
    bool IsActive,
    string Key,
    int Depth);

public sealed record CreateNodeRequest(int? ParentId, string Code, string Title);

public sealed record UpdateNodeRequest(string Code, string Title);

public sealed record MoveNodeRequest(int? ParentId);

public sealed record RolePermissionsResponse(int RoleId, IReadOnlyList<int> NodeIds);

public sealed record UpdateRolePermissionsRequest(IReadOnlyList<int> NodeIds);

public sealed record SecuritySettingDto(string Key, string Value, string Title);

public sealed record UpdateSecuritySettingRequest(string Value);

public sealed record LoginAuditDto(
    int Id,
    string UserName,
    int? UserId,
    bool Succeeded,
    string? Reason,
    string? Ip,
    string? UserAgent,
    DateTimeOffset At);

public sealed record AuditQuery(
    DateTimeOffset? From,
    DateTimeOffset? To,
    string? UserName,
    bool? Succeeded,
    int Page,
    int PageSize);
