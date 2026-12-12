namespace Erp.Contracts.Security;

public sealed record LoginRequest(string UserName, string Password, string? DeviceName);

public sealed record RefreshRequest(string RefreshToken);

public sealed record LogoutRequest(string? RefreshToken);

public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public sealed record LoginResponse(string AccessToken, string RefreshToken, DateTimeOffset ExpiresAt, bool MustChangePassword);

public sealed record MeResponse(
    Guid Id,
    string UserName,
    string DisplayName,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> PermissionKeys,
    long PermissionVersion,
    bool MustChangePassword,
    int IdleTimeoutMinutes,
    int AccessTokenMinutes);

public sealed record SessionResponse(
    Guid Id,
    string? DeviceName,
    string? UserAgent,
    string? Ip,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt,
    DateTimeOffset AbsoluteExpiresAt,
    bool IsCurrent);
