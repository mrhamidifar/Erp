namespace Erp.UI.Shared.Registry;
public class InMemoryWindowRegistry : IWindowRegistry
{
    public IReadOnlyList<WindowDescriptor> Windows { get; } = [
        new("about", "درباره سامانه", "ⓘ", typeof(Erp.UI.Shared.Desktop.Content.AboutWindow), "سامانه", new(520,360), new(300,220)),
        new("sample-form", "فرم نمونه", "▤", typeof(Erp.UI.Shared.Desktop.Content.SampleFormWindow), "نمونه‌ها", new(580,440), new(320,260))];
}
