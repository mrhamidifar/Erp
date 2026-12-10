namespace Erp.UI.Shared.Registry;
public interface IWindowRegistry
{
    Task<IReadOnlyList<WindowDescriptor>> GetWindowsAsync(CancellationToken cancellationToken);
}
