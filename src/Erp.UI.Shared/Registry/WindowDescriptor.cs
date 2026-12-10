namespace Erp.UI.Shared.Registry;
public record WindowSize(double Width, double Height);
public record WindowDescriptor(string Code, string Title, string Icon, Type ComponentType, string ModulePath,
    WindowSize DefaultSize, WindowSize MinSize, string? PermissionKey = null);
