using Erp.UI.Shared.Registry;
namespace Erp.UI.Shared.Desktop.State;
public class WindowInstance(WindowDescriptor descriptor, WindowGeometry geometry)
{
    public long Sequence { get; internal set; }
    public string Title { get; internal set; } = descriptor.Title;
    public Guid Id { get; } = Guid.NewGuid();
    public WindowDescriptor Descriptor { get; } = descriptor;
    /// <summary>پارامترهای شروع پنجره (DynamicComponent.Parameters) برای باز کردن فرم با شناسه.</summary>
    public System.Collections.Generic.IDictionary<string, object>? Parameters { get; internal set; }
    public WindowGeometry Geometry { get; internal set; } = geometry;
    public WindowGeometry NormalGeometry { get; internal set; } = geometry;
    public WindowMode Mode { get; internal set; }
    public WindowMode BeforeMinimize { get; internal set; }
    public int ZIndex { get; internal set; }
}
