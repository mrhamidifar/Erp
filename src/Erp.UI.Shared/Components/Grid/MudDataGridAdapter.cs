using System.Collections;
using System.Reflection;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace Erp.UI.Shared.Components.Grid;

/// <summary>
/// Small documented adapter for the MudDataGrid v9 limitations used by ErpDataGrid:
/// column list enumeration (RenderedColumns is not exposed publicly) and column Hide/Show helpers.
/// Everything else uses MudBlazor's public API/properties. Keep MudBlazor reflection confined to this class.
/// Covered by MudDataGridAdapterTests; ErpDataGrid must not use reflection directly.
/// </summary>
internal static class MudDataGridAdapter
{
    public static IReadOnlyList<Column<T>> RenderedColumns<T>(MudDataGrid<T>? grid)
    {
        if (grid is null) return [];
        // MudDataGrid v9 keeps its rendered column list in a non-public instance field; isolated adapter only.
        var field = typeof(MudDataGrid<T>).GetField("RenderedColumns", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        return field?.GetValue(grid) is IEnumerable columns ? columns.Cast<Column<T>>().ToList() : [];
    }

    public static void SetCurrentPage<T>(MudDataGrid<T> grid, int pageIndex)
    {
#pragma warning disable BL0005 // MudDataGrid exposes CurrentPage as a component parameter; the owner grid drives paging from ErpGridPager.
        grid.CurrentPage = pageIndex;
#pragma warning restore BL0005
    }

    public static string? ColumnTitle<T>(Column<T> column)
    {
        if (!string.IsNullOrWhiteSpace(column.Title)) return column.Title;
        var propertyName = column.PropertyName;
        return string.IsNullOrWhiteSpace(propertyName) || Guid.TryParse(propertyName, out _) ? null : propertyName;
    }

    public static string? PropertyName<T>(Column<T> column) =>
        string.IsNullOrWhiteSpace(column.PropertyName) ? null : column.PropertyName;

    public static Func<T, object?>? SortBy<T>(Column<T> column) => column.SortBy;

#pragma warning disable MUD0012 // Column<T> audit is isolated here; live hidden state is tracked by ErpDataGrid's keyed map, this is the initial parameter fallback.
    public static bool IsHidden<T>(Column<T> column) => column.Hidden;

    public static int? ColumnOrder<T>(Column<T> column) => column.Order;
#pragma warning restore MUD0012

    public static async Task SetColumnHiddenAsync<T>(Column<T> column, bool hide)
    {
        var method = typeof(Column<T>).GetMethod(hide ? "HideAsync" : "ShowAsync", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, Type.EmptyTypes);
        if (method?.Invoke(column, null) is Task task)
        {
            await task;
            return;
        }
        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?> { ["Hidden"] = hide });
        await column.SetParametersAsync(parameters);
    }

    public static Task SetColumnOrderAsync<T>(Column<T> column, int order) =>
        column.SetParametersAsync(ParameterView.FromDictionary(new Dictionary<string, object?> { ["Order"] = order }));
}
