using Erp.UI.Shared.Desktop.State;
using Erp.UI.Shared.Registry;
namespace Erp.UI.Shared.Tests;
public class WindowLifecycleTests
{
    [Fact] public async Task LifecyclePreservesNormalGeometryAndEnforcesLimit()
    {
        var state = new DesktopState();
        var descriptor = (await new InMemoryWindowRegistry().GetWindowsAsync(CancellationToken.None)).First();
        var changes = 0; state.Changed += () => changes++;
        var w = state.Open(descriptor);
        state.Move(w.Id, 80, 90); state.Resize(w.Id, 600, 400);
        var normal = w.Geometry;
        state.Snap(w.Id, WindowMode.SnappedLeft, 1200, 800);
        Assert.Equal(new WindowGeometry(600, 0, 600, 800), w.Geometry); // logical left mirrors in RTL
        state.Minimize(w.Id); Assert.Equal(WindowMode.Minimized, w.Mode);
        Assert.Null(state.FocusedId);
        state.Restore(w.Id); Assert.Equal(WindowMode.SnappedLeft, w.Mode);
        state.Maximize(w.Id, 1200, 800); Assert.Equal(new WindowGeometry(0,0,1200,800), w.Geometry);
        state.Restore(w.Id); Assert.Equal(normal, w.Geometry);
        for (var i = 1; i < DesktopState.MaxOpenWindows; i++) state.Open(descriptor);
        Assert.Throws<InvalidOperationException>(() => state.Open(descriptor));
        state.Close(w.Id); Assert.DoesNotContain(w, state.Windows);
        Assert.True(changes >= 20);
    }
    [Fact] public async Task GeometryIsClampedToViewportAndMinimum()
    {
        var state = new DesktopState(); var w = state.Open((await new InMemoryWindowRegistry().GetWindowsAsync(CancellationToken.None)).First());
        state.SetViewport(900,600);
        state.Move(w.Id, -50, 9999); state.Resize(w.Id, 1, 9999);
        Assert.Equal(0, w.Geometry.X);
        Assert.True(w.Geometry.Y + w.Geometry.Height <= 600);
        Assert.True(w.Geometry.Width >= w.Descriptor.MinSize.Width);
        state.Snap(w.Id, WindowMode.SnappedRight, 900,600);
        Assert.Equal(0, w.Geometry.X);
        state.Close(Guid.NewGuid()); state.Focus(Guid.NewGuid());
    }

    [Fact] public async Task West_edge_resize_at_right_boundary_commits_new_x_with_new_width()
    {
        var state = new DesktopState(); var w = state.Open((await new InMemoryWindowRegistry().GetWindowsAsync(CancellationToken.None)).First());
        state.SetViewport(1440, 840);
        state.Move(w.Id, 940, 100); state.Resize(w.Id, 500, 520); // right edge reaches viewport width
        // CommitGeometry must apply position+size atomically; sequential Move(old width) clamps X first.
        state.CommitGeometry(w.Id, 980, 100, 460, 520);
        Assert.Equal(new WindowGeometry(980, 100, 460, 520), w.Geometry);
    }
}
