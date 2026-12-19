namespace Erp.UI.Shared.Components.Grid;

/// <summary>Resolved grid column metadata: stable key, current title, source property, visibility and order.</summary>
public sealed record ErpGridColumnInfo(string Key, string Title, string? PropertyName, bool Hidden, int Order);

/// <summary>Column visibility change requested from settings panel.</summary>
public sealed record ErpGridColumnToggle(string Key, bool Visible);

/// <summary>Column move (reorder) requested from settings panel.</summary>
public sealed record ErpGridColumnMove(string Key, int Delta);
