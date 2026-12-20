using Erp.UI.Shared.Registry;
namespace Erp.UI.Shared.Tests;
public class RegistryContractTests
{
    [Fact] public void RegistryExposesCancellableAsyncDiscoveryOnly()
    {
        var method = typeof(IWindowRegistry).GetMethod("GetWindowsAsync", [typeof(CancellationToken)]);
        Assert.NotNull(method);
        Assert.Equal(typeof(Task<IReadOnlyList<WindowDescriptor>>), method.ReturnType);
        Assert.Null(typeof(IWindowRegistry).GetProperty("Windows"));
    }
}

public class WindowRegistryInventoryTests
{
    [Fact]
    public async Task All_thirteen_registry_windows_and_permission_keys_are_preserved()
    {
        var windows = await new InMemoryWindowRegistry().GetWindowsAsync(CancellationToken.None);
        Assert.Equal(13, windows.Count);
        Assert.Equal(
            ["about", "sample-form", "composition-sample", "sales-order", "sales-order-list", "sales-trash",
             "security-users", "security-roles", "security-role-permissions", "security-nodes",
             "security-sessions", "security-audit", "security-settings"],
            windows.Select(w => w.Code).ToArray());
        Assert.All(windows, w =>
        {
            Assert.True(typeof(Microsoft.AspNetCore.Components.IComponent).IsAssignableFrom(w.ComponentType));
            Assert.False(string.IsNullOrWhiteSpace(w.Title));
            Assert.False(string.IsNullOrWhiteSpace(w.ModulePath));
        });
        var byCode = windows.ToDictionary(w => w.Code, StringComparer.Ordinal);
        Assert.Equal(10, byCode.Values.Count(w => w.PermissionKey is not null));
        Assert.Equal("sales.orders.sales_order", byCode["sales-order-list"].PermissionKey);
        Assert.Equal("security.users.user_list", byCode["security-users"].PermissionKey);
        Assert.Equal("security.settings.security_settings", byCode["security-settings"].PermissionKey);
        Assert.Equal(typeof(Erp.UI.Shared.Security.RolesWindow), byCode["security-roles"].ComponentType);
    }
}
