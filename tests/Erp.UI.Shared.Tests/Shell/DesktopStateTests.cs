namespace Erp.UI.Shared.Tests;
public class DesktopStateTests
{
    [Fact]
    public void CircuitDesktopStateIsAvailable()
    {
        Assert.NotNull(typeof(Erp.UI.Shared._Imports).Assembly.GetType("Erp.UI.Shared.Desktop.State.DesktopState"));
    }
}
