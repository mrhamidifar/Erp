namespace Erp.UI.Shared.Desktop.State;

/// <summary>ERP-074-15: آخرین‌ها و پربازدیدها (per-circuit؛ ساختار قابل ارتقا به DB).</summary>
public sealed class RecentActivityStore
{
    private readonly List<string> recentWindows = [];
    private readonly Dictionary<int, (string Label, int Count)> records = [];

    public IReadOnlyList<string> RecentWindows => recentWindows;
    public IReadOnlyList<(int Id, string Label, int Count)> TopRecords =>
        records.OrderByDescending(r => r.Value.Count).ThenBy(r => r.Key).Select(r => (r.Key, r.Value.Label, r.Value.Count)).ToList();

    public void WindowOpened(string code)
    {
        recentWindows.Remove(code);
        recentWindows.Insert(0, code);
        if (recentWindows.Count > 8) recentWindows.RemoveAt(recentWindows.Count - 1);
    }

    public void RecordOpened(int id, string label)
    {
        var count = records.TryGetValue(id, out var existing) ? existing.Count : 0;
        records[id] = (label, count + 1);
    }
}
