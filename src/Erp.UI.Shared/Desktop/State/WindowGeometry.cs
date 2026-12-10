namespace Erp.UI.Shared.Desktop.State;
public record WindowGeometry(double X, double Y, double Width, double Height);
public enum WindowMode { Normal, Minimized, Maximized, SnappedLeft, SnappedRight }
