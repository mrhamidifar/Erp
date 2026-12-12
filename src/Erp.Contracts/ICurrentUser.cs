namespace Erp.Contracts;

/// <summary>
/// Authenticated user as seen by the UI. Permission checks use the same prefix rule as the API.
/// </summary>
public interface ICurrentUser
{
    Guid? UserId { get; }
    string? UserName { get; }
    string? DisplayName { get; }
    IReadOnlyCollection<string> Roles { get; }
    bool IsAuthenticated { get; }
    bool HasPermission(string key);
}
