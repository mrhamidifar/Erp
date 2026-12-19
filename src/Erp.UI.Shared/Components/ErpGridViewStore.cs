using Erp.Contracts.Ui;

namespace Erp.UI.Shared.Components;

/// <summary>نمای ذخیره‌شدهٔ گرید: ستون‌های پنهان/ترتیب + سورت + فیلتر؛ مالکیت userId سمت سرور است.</summary>
public sealed record ErpGridView(
    string Name,
    IReadOnlyList<string> HiddenColumns,
    string? SortProperty,
    bool SortDescending,
    IReadOnlyDictionary<string, string>? Filters = null,
    int Id = 0,
    string? GridKey = null,
    IReadOnlyList<string>? ColumnOrder = null);

/// <summary>ذخیره‌سازی per-user نماهای گرید (backed by سرور/DB در Web و in-memory در تست‌ها).</summary>
public interface IErpGridViewStore
{
    Task<IReadOnlyList<ErpGridView>> GetAsync(string gridKey, CancellationToken cancellationToken = default);
    Task<ErpGridView> SaveAsync(string gridKey, ErpGridView view, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public sealed class InMemoryGridViewStore : IErpGridViewStore
{
    private readonly Dictionary<string, List<ErpGridView>> views = new(StringComparer.Ordinal);
    private int nextId;

    public Task<IReadOnlyList<ErpGridView>> GetAsync(string gridKey, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<ErpGridView>>(views.TryGetValue(gridKey ?? "", out var list) ? list.ToList() : []);

    public Task<ErpGridView> SaveAsync(string gridKey, ErpGridView view, CancellationToken cancellationToken = default)
    {
        var key = gridKey ?? "";
        if (!views.TryGetValue(key, out var list)) views[key] = list = [];
        var index = list.FindIndex(v => string.Equals(v.Name, view.Name, StringComparison.Ordinal));
        if (index >= 0)
        {
            var saved = view with { Id = list[index].Id, GridKey = key };
            list[index] = saved;
            return Task.FromResult(saved);
        }
        var created = view with { Id = ++nextId, GridKey = key };
        list.Add(created);
        return Task.FromResult(created);
    }

    public Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        foreach (var list in views.Values) list.RemoveAll(v => v.Id == id);
        return Task.CompletedTask;
    }
}

/// <summary>پل نمای گرید به API ترجیحات (framework-agnostic تا در Web و تست قابل استفاده باشد).</summary>
public sealed class RemoteGridViewStore(IUiPreferencesApi api) : IErpGridViewStore
{
    public async Task<IReadOnlyList<ErpGridView>> GetAsync(string gridKey, CancellationToken cancellationToken = default)
    {
        var rows = await api.GetGridViewsAsync(gridKey, cancellationToken);
        return rows.Select(Map).ToList();
    }

    public async Task<ErpGridView> SaveAsync(string gridKey, ErpGridView view, CancellationToken cancellationToken = default)
    {
        var saved = await api.SaveGridViewAsync(new SaveUiGridViewRequest(
            gridKey,
            view.Name,
            view.HiddenColumns,
            view.ColumnOrder ?? [],
            view.SortProperty,
            view.SortDescending,
            view.Filters), cancellationToken);
        return Map(saved);
    }

    public Task DeleteAsync(int id, CancellationToken cancellationToken = default) => api.DeleteGridViewAsync(id, cancellationToken);

    private static ErpGridView Map(UiGridViewDto dto) => new(
        dto.Name,
        dto.HiddenColumns ?? [],
        dto.SortProperty,
        dto.SortDescending,
        dto.Filters,
        dto.Id,
        dto.GridKey,
        dto.ColumnOrder ?? []);
}
