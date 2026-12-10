using Erp.UI.Shared.Registry;
namespace Erp.UI.Shared.Desktop.State;
public class WindowInstance(WindowDescriptor descriptor, WindowGeometry geometry)
{
    public Guid Id { get; } = Guid.NewGuid();
    public WindowDescriptor Descriptor { get; } = descriptor;
    public WindowGeometry Geometry { get; internal set; } = geometry;
    public WindowGeometry NormalGeometry { get; internal set; } = geometry;
    public WindowMode Mode { get; internal set; }
    public WindowMode BeforeMinimize { get; internal set; }
    public int ZIndex { get; internal set; }
}
