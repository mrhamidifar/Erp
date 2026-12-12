namespace Erp.Contracts.Security;

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int Total);

public sealed record UserListItem(
    Guid Id,
    string UserName,
    string DisplayName,
    bool IsActive,
    bool MustChangePassword,
    IReadOnlyList<string> Roles);

public sealed record CreateUserRequest(
    string UserName,
    string DisplayName,
    string Password,
    IReadOnlyList<Guid> RoleIds,
    bool MustChangePassword);

public sealed record UpdateUserRequest(string DisplayName, bool IsActive, IReadOnlyList<Guid> RoleIds);

public sealed record ResetPasswordRequest(string NewPassword, bool MustChangePassword);

public sealed record RoleListItem(Guid Id, string Name, string? Description, int UserCount, int PermissionCount);

public sealed record RoleRequest(string Name, string? Description);

public sealed record NodeKindDto(int Id, string Code, string Title, int Depth);
public sealed record ActionCatalogDto(int Id, string Code, string Title, int SortOrder);

public sealed record PermissionNodeDto(
    Guid Id,
    Guid? ParentId,
    int NodeKindId,
    string KindCode,
    string Code,
    string Title,
    int SortOrder,
    bool IsActive,
    string Key,
    int Depth);

public sealed record CreateNodeRequest(Guid? ParentId, string Code, string Title);

public sealed record UpdateNodeRequest(string Code, string Title);

public sealed record MoveNodeRequest(Guid? ParentId);

public sealed record RolePermissionsResponse(Guid RoleId, IReadOnlyList<Guid> NodeIds);

public sealed record UpdateRolePermissionsRequest(IReadOnlyList<Guid> NodeIds);

public sealed record SecuritySettingDto(string Key, string Value, string Title);

public sealed record UpdateSecuritySettingRequest(string Value);

public sealed record LoginAuditDto(
    Guid Id,
    string UserName,
    Guid? UserId,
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
