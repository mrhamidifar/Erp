using Erp.UI.Shared.Registry;
namespace Erp.UI.Shared.Desktop.State;
public static class WindowSearch
{
    public static bool Matches(WindowDescriptor descriptor, string query, string? title = null) =>
        (title ?? descriptor.Title).Contains(query, StringComparison.OrdinalIgnoreCase) ||
        descriptor.Code.Contains(query, StringComparison.OrdinalIgnoreCase) ||
        descriptor.ModulePath.Contains(query, StringComparison.OrdinalIgnoreCase);
}
