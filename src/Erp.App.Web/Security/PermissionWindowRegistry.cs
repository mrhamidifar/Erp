using Erp.Contracts;
using Erp.UI.Shared.Registry;
using Erp.UI.Shared.Security;

namespace Erp.App.Web.Security;

public sealed class PermissionWindowRegistry(IWindowRegistry inner, ICurrentUser currentUser, IConfiguration? configuration = null) : IWindowRegistry, IPermissionRefreshNotifier
{
    public event Action? Changed
    {
        add { if (currentUser is IPermissionRefreshNotifier notifier) notifier.Changed += value; }
        remove { if (currentUser is IPermissionRefreshNotifier notifier) notifier.Changed -= value; }
    }
    public Task RefreshAsync(CancellationToken cancellationToken = default) =>
        currentUser is IPermissionRefreshNotifier notifier ? notifier.RefreshAsync(cancellationToken) : Task.CompletedTask;

    public async Task<IReadOnlyList<WindowDescriptor>> GetWindowsAsync(CancellationToken cancellationToken)
    {
        var windows = await inner.GetWindowsAsync(cancellationToken);
        if (configuration?.GetValue("Security:Enabled", true) == false)
            return windows.Where(window => !window.Code.StartsWith("security-", StringComparison.OrdinalIgnoreCase)
                && window.PermissionKey?.StartsWith("security", StringComparison.OrdinalIgnoreCase) != true
                && window.ComponentType.Namespace != "Erp.UI.Shared.Security").ToList();
        return windows.AllowedFor(currentUser);
    }
}
