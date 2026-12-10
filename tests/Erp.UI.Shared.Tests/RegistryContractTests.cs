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
