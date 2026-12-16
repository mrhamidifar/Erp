namespace Erp.UI.Shared.Components;

/// <summary>نمای ذخیره‌شدهٔ گرید (ERP-074-10): ستون‌های پنهان + سورت + فیلتر؛ قابل سریال‌سازی برای ارتقا به DB.</summary>
public sealed record ErpGridView(
    string Name,
    IReadOnlyList<string> HiddenColumns,
    string? SortProperty,
    bool SortDescending,
    IReadOnlyDictionary<string, string>? Filters = null,
    long UserId = 0,
    string? GridKey = null);

/// <summary>Per-user grid view store; current in-memory (per-circuit) impl, shape is DB-upgradeable.</summary>
public interface IErpGridViewStore
{
    IReadOnlyList<ErpGridView> Get(string userKey, string gridKey);
    void Save(string userKey, string gridKey, ErpGridView view);
}

public sealed class InMemoryGridViewStore : IErpGridViewStore
{
    private readonly Dictionary<string, List<ErpGridView>> views = new(StringComparer.Ordinal);

    public IReadOnlyList<ErpGridView> Get(string userKey, string gridKey) =>
        views.TryGetValue(Key(userKey, gridKey), out var list) ? list : [];

    public void Save(string userKey, string gridKey, ErpGridView view)
    {
        var key = Key(userKey, gridKey);
        if (!views.TryGetValue(key, out var list)) views[key] = list = [];
        var index = list.FindIndex(v => string.Equals(v.Name, view.Name, StringComparison.Ordinal));
        if (index >= 0) list[index] = view; else list.Add(view);
    }

    private static string Key(string userKey, string gridKey) => (userKey ?? "") + "|" + (gridKey ?? "");
}