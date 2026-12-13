using Erp.Contracts;
using Erp.UI.Shared.Registry;
using Erp.UI.Shared.Security;

namespace Erp.App.Web.Security;

public sealed class PermissionWindowRegistry(IWindowRegistry inner, ICurrentUser currentUser) : IWindowRegistry, IPermissionRefreshNotifier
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
        return windows.AllowedFor(currentUser);
    }
}
