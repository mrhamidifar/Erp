namespace Erp.UI.Shared.Registry;
public class InMemoryWindowRegistry : IWindowRegistry
{
    private static readonly IReadOnlyList<WindowDescriptor> windows = [
        new("about", "درباره سامانه", MudBlazor.Icons.Material.Filled.Info, typeof(Erp.UI.Shared.Desktop.Content.AboutWindow), "سامانه", new(520,360), new(300,220)),
        new("sample-form", "فرم نمونه", MudBlazor.Icons.Material.Filled.Description, typeof(Erp.UI.Shared.Desktop.Content.SampleFormWindow), "نمونه‌ها", new(580,440), new(320,260))];

    public Task<IReadOnlyList<WindowDescriptor>> GetWindowsAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(windows);
    }
}
