using Erp.Contracts.Security;
namespace Erp.UI.Shared.Security;

/// <summary>Explicit grants are minimal. Inherited children cannot negate an ancestor grant.</summary>
public sealed class PermissionTreeState(IReadOnlyList<PermissionNodeDto> nodes, IReadOnlyList<int> grants)
{
    private readonly HashSet<int> selected = [.. grants];
    public IReadOnlyCollection<int> Grants => selected.ToArray();
    private PermissionNodeDto Find(int id) => nodes.Single(x => x.Id == id);
    private static bool Descendant(PermissionNodeDto child, PermissionNodeDto parent) => child.Key.StartsWith(parent.Key + ".", StringComparison.Ordinal);
    public bool IsInherited(int id) => nodes.Any(x => selected.Contains(x.Id) && Descendant(Find(id), x));
    public bool? Checked(int id)
    {
        if (selected.Contains(id) || IsInherited(id)) return true;
        return nodes.Any(x => selected.Contains(x.Id) && Descendant(x, Find(id))) ? null : false;
    }
    public void Toggle(int id, bool value)
    {
        if (IsInherited(id)) return;
        selected.RemoveWhere(x => x == id || Descendant(Find(x), Find(id)));
        if (value) selected.Add(id);
    }
}
