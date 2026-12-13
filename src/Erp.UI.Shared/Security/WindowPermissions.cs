using Erp.Contracts;
using Erp.UI.Shared.Registry;

namespace Erp.UI.Shared.Security;

/// <summary>
/// Implemented by the host when it can refresh the signed-in user's permission set without
/// a logout. The desktop shell polls it so a RolePermission change takes effect in-place.
/// </summary>
public interface IPermissionRefreshNotifier
{
    event Action? Changed;
    Task RefreshAsync(CancellationToken cancellationToken = default);
}

public static class WindowPermissions
{
    /// <summary>Host authorization fails closed when the mandatory page permission key is missing.</summary>
    public static bool IsAllowed(this WindowDescriptor descriptor, ICurrentUser user) =>
        !string.IsNullOrWhiteSpace(descriptor.PermissionKey) && user.HasPermission(descriptor.PermissionKey);

    public static IReadOnlyList<WindowDescriptor> AllowedFor(this IEnumerable<WindowDescriptor> windows, ICurrentUser user) =>
        windows.Where(window => window.IsAllowed(user)).ToList();
}
