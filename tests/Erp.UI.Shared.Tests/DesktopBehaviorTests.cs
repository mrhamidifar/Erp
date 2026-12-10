using Erp.UI.Shared.Desktop.State;
using Erp.UI.Shared.Registry;
namespace Erp.UI.Shared.Tests;
public class DesktopBehaviorTests
{
    [Fact]
    public async Task OpenAllowsMultipleInstancesAndRaisesFocus()
    {
        var state = new DesktopState();
        var descriptor = (await new InMemoryWindowRegistry().GetWindowsAsync(CancellationToken.None)).First();
        var first = state.Open(descriptor);
        var second = state.Open(descriptor);
        Assert.NotEqual(first.Id, second.Id);
        Assert.Equal(second.Id, state.FocusedId);
        state.Focus(first.Id);
        Assert.Equal(first.Id, state.FocusedId);
        Assert.True(first.ZIndex > second.ZIndex);
    }
}
