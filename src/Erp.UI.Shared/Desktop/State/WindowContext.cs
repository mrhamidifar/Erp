namespace Erp.UI.Shared.Desktop.State;
public sealed class WindowContext(DesktopState state, Guid id)
{
    public DesktopState State => state;
    public Guid WindowId => id;
    public void SetTitle(string title) => state.SetTitle(id, title);
}
