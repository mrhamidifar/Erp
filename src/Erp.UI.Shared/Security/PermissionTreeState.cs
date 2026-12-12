using Erp.Contracts.Security;
namespace Erp.UI.Shared.Security;

/// <summary>Explicit grants are minimal. Inherited children cannot negate an ancestor grant.</summary>
public sealed class PermissionTreeState(IReadOnlyList<PermissionNodeDto> nodes, IReadOnlyList<Guid> grants)
{
    private readonly HashSet<Guid> selected = [.. grants];
    public IReadOnlyCollection<Guid> Grants => selected.ToArray();
    private PermissionNodeDto Find(Guid id) => nodes.Single(x => x.Id == id);
    private static bool Descendant(PermissionNodeDto child, PermissionNodeDto parent) => child.Key.StartsWith(parent.Key + ".", StringComparison.Ordinal);
    public bool IsInherited(Guid id) => nodes.Any(x => selected.Contains(x.Id) && Descendant(Find(id), x));
    public bool? Checked(Guid id)
    {
        if (selected.Contains(id) || IsInherited(id)) return true;
        return nodes.Any(x => selected.Contains(x.Id) && Descendant(x, Find(id))) ? null : false;
    }
    public void Toggle(Guid id, bool value)
    {
        if (IsInherited(id)) return;
        selected.RemoveWhere(x => x == id || Descendant(Find(x), Find(id)));
        if (value) selected.Add(id);
    }
}
