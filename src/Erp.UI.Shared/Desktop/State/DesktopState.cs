namespace Erp.UI.Shared.Desktop.State;
public class DesktopState
{
    public const int MaxOpenWindows = 12;
    private long sequence;
    private double viewportWidth = 1440, viewportHeight = 840;
    private readonly List<WindowInstance> windows = [];
    private WindowInstance? Find(Guid id) => windows.FirstOrDefault(w => w.Id == id);
    public void SetViewport(double width, double height)
    {
        viewportWidth = Math.Max(1, width); viewportHeight = Math.Max(1, height);
        foreach (var w in windows)
        {
            w.Geometry = w.Mode is WindowMode.Maximized or WindowMode.SnappedLeft or WindowMode.SnappedRight
                ? SpecialGeometry(w.Mode) : Clamp(w, w.Geometry);
        }
        Changed?.Invoke();
    }
    private WindowGeometry Clamp(WindowInstance w, WindowGeometry g)
    {
        var width = Math.Clamp(g.Width, Math.Min(w.Descriptor.MinSize.Width, viewportWidth), viewportWidth);
        var height = Math.Clamp(g.Height, Math.Min(w.Descriptor.MinSize.Height, viewportHeight), viewportHeight);
        return new(Math.Clamp(g.X, 0, viewportWidth - width), Math.Clamp(g.Y, 0, viewportHeight - height), width, height);
    }
    public void Close(Guid id)
    {
        var w = Find(id); if (w is null) return;
        closeGuards.Remove(id);
        windows.Remove(w);
        if (FocusedId == id) FocusedId = windows.LastOrDefault(x => x.Mode != WindowMode.Minimized)?.Id;
        Changed?.Invoke();
    }
    private readonly Dictionary<Guid, Func<Task<bool>>> closeGuards = new();

    /// <summary>ثبت محافظ بستن پنجره (Dirty Guard): اگر guard مقدار false برگرداند، پنجره بسته نمی‌شود.</summary>
    public void RegisterCloseGuard(Guid id, Func<Task<bool>> guard) => closeGuards[id] = guard;
    public void RemoveCloseGuard(Guid id) => closeGuards.Remove(id);

    /// <summary>درخواست بستن پنجره از مسیرهای کاربر (دکمهٔ ×، Esc): ابتدا guard پرسیده می‌شود.</summary>
    public async Task<bool> RequestCloseAsync(Guid id)
    {
        if (Find(id) is null) return true;
        if (closeGuards.TryGetValue(id, out var guard))
        {
            bool allow;
            try { allow = await guard(); } catch { allow = true; }
            if (!allow) return false;
        }
        Close(id);
        return true;
    }
    public void Minimize(Guid id)
    {
        var w = Find(id); if (w is null || w.Mode == WindowMode.Minimized) return;
        w.BeforeMinimize = w.Mode; w.Mode = WindowMode.Minimized;
        if (FocusedId == id) FocusedId = windows.LastOrDefault(x => x.Mode != WindowMode.Minimized)?.Id;
        Changed?.Invoke();
    }
    public void Restore(Guid id)
    {
        var w = Find(id); if (w is null) return;
        if (w.Mode == WindowMode.Minimized) w.Mode = w.BeforeMinimize;
        else { w.Mode = WindowMode.Normal; w.Geometry = Clamp(w, w.NormalGeometry); }
        Focus(id);
    }
    /// <summary>اعمال اتمیک هندل درگ/ریسایز: موقعیت و اندازه با هم clamp می‌شوند (Move با عرض قدیمی X جدید را در لبهٔ راست می‌بُرید).</summary>
    public void CommitGeometry(Guid id, double x, double y, double width, double height)
    {
        var w = Find(id); if (w is null) return;
        w.Mode = WindowMode.Normal;
        w.Geometry = Clamp(w, new WindowGeometry(x, y, width, height));
        w.NormalGeometry = w.Geometry; Changed?.Invoke();
    }
    public void Move(Guid id, double x, double y)
    {
        var w = Find(id); if (w is null) return;
        w.Mode = WindowMode.Normal; w.Geometry = Clamp(w, w.Geometry with { X = x, Y = y });
        w.NormalGeometry = w.Geometry; Changed?.Invoke();
    }
    public void Resize(Guid id, double width, double height)
    {
        var w = Find(id); if (w is null) return;
        w.Mode = WindowMode.Normal; w.Geometry = Clamp(w, w.Geometry with { Width = width, Height = height });
        w.NormalGeometry = w.Geometry; Changed?.Invoke();
    }
    public void Maximize(Guid id, double width, double height) => Snap(id, WindowMode.Maximized, width, height);
    public void Snap(Guid id, WindowMode mode, double width, double height)
    {
        var w = Find(id); if (w is null) return;
        viewportWidth = Math.Max(1, width); viewportHeight = Math.Max(1, height);
        if (w.Mode == WindowMode.Normal) w.NormalGeometry = w.Geometry;
        w.Mode = mode; w.Geometry = SpecialGeometry(mode); Focus(id);
    }
    private WindowGeometry SpecialGeometry(WindowMode mode) => mode == WindowMode.Maximized
        ? new(0, 0, viewportWidth, viewportHeight)
        : new(mode == WindowMode.SnappedLeft ? viewportWidth / 2 : 0, 0, viewportWidth / 2, viewportHeight);
    public IReadOnlyList<WindowInstance> Windows => windows.AsReadOnly();
    public Guid? FocusedId { get; private set; }
    public event Action? Changed;
    public WindowInstance Open(Erp.UI.Shared.Registry.WindowDescriptor descriptor, System.Collections.Generic.IDictionary<string, object>? parameters = null)
    {
        if (windows.Count >= MaxOpenWindows) throw new InvalidOperationException("حداکثر 12 پنجره مجاز است.");
        var width = Math.Min(descriptor.DefaultSize.Width, viewportWidth * .7);
        var height = Math.Min(descriptor.DefaultSize.Height, viewportHeight * .75);
        const int inset = 24;
        var slots = Math.Max(1, (int)(Math.Max(0, Math.Min(viewportWidth - width, viewportHeight - height) - inset) / 32) + 1);
        var offset = inset + windows.Count % slots * 32;
        var window = new WindowInstance(descriptor, new(viewportWidth - width - offset, offset, width, height)) { Parameters = parameters };
        window.Sequence = ++sequence;
        var duplicate = windows.Count(w => w.Descriptor.Code == descriptor.Code) + 1;
        if (duplicate > 1) window.Title += " (" + PersianDigits.Format(duplicate.ToString(System.Globalization.CultureInfo.InvariantCulture)) + ")";
        window.Geometry = Clamp(window, window.Geometry);
        window.NormalGeometry = window.Geometry;
        windows.Add(window);
        Focus(window.Id);
        return window;
    }
    public void SetTitle(Guid id, string title)
    {
        var w = Find(id); if (w is null) return;
        w.Title = title; Changed?.Invoke();
    }
    public void Focus(Guid id)
    {
        var window = windows.FirstOrDefault(w => w.Id == id);
        if (window is null) return;
        windows.Remove(window);
        windows.Add(window);
        for (var i = 0; i < windows.Count; i++) windows[i].ZIndex = 10 + i;
        FocusedId = id;
        Changed?.Invoke();
    }
}
