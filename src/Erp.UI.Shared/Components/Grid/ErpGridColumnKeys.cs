namespace Erp.UI.Shared.Components.Grid;

/// <summary>Stable column keys (independent of the Persian display title) and legacy saved-view mapping.</summary>
public static class ErpGridColumnKeys
{
    public static string Resolve(string title, string? propertyName, string? identifier, IReadOnlyDictionary<string, string>? explicitKeys = null)
    {
        if (explicitKeys is not null && explicitKeys.TryGetValue(title, out var mapped) && !string.IsNullOrWhiteSpace(mapped))
            return mapped.Trim();
        if (!string.IsNullOrWhiteSpace(propertyName) && !Guid.TryParse(propertyName, out _))
            return "prop:" + propertyName.Trim();
        if (!string.IsNullOrWhiteSpace(identifier) && !Guid.TryParse(identifier, out _))
            return "id:" + identifier.Trim();
        return "title:" + title.Trim();
    }

    /// <summary>
    /// Maps saved HiddenColumns/ColumnOrder entries to current stable keys.
    /// Exact key match wins. Otherwise a legacy title maps only when it uniquely identifies one column;
    /// unknown or duplicate legacy titles are ignored (never assigned to an arbitrary column).
    /// </summary>
    public static IReadOnlyList<string> MapSavedEntries(IEnumerable<string>? saved, IReadOnlyList<(string Key, string Title)> columns)
    {
        if (saved is null) return [];
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var result = new List<string>();
        foreach (var entry in saved)
        {
            if (string.IsNullOrWhiteSpace(entry)) continue;
            string? key = columns.Any(c => string.Equals(c.Key, entry, StringComparison.Ordinal)) ? entry : null;
            if (key is null)
            {
                var titleMatches = columns.Where(c => string.Equals(c.Title, entry, StringComparison.Ordinal)).Select(c => c.Key).Distinct(StringComparer.Ordinal).ToList();
                if (titleMatches.Count == 1) key = titleMatches[0];
            }
            if (key is not null && columns.Any(c => string.Equals(c.Key, key, StringComparison.Ordinal)) && seen.Add(key)) result.Add(key);
        }
        return result;
    }
}
