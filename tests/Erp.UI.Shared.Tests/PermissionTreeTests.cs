using Erp.Contracts.Security;
namespace Erp.UI.Shared.Tests;
public sealed class PermissionTreeTests
{
    private static PermissionNodeDto Node(int depth) => new(depth, depth == 1 ? null : depth - 1, depth, "", "n", "گره", 0, true, string.Join('.', Enumerable.Repeat("n",depth)), depth);
    [Fact]
    public void AncestorGrantIsInheritedWithoutExpandingPersistedGrants()
    {
        var type = typeof(Erp.UI.Shared._Imports).Assembly.GetType("Erp.UI.Shared.Security.PermissionTreeState"); Assert.NotNull(type);
        dynamic tree = Activator.CreateInstance(type, (object)Enumerable.Range(1,5).Select(Node).ToArray(), (object)new[] { Node(1).Id })!;
        Assert.True((bool)tree.IsInherited(Node(5).Id));
        Assert.True((bool?)tree.Checked(Node(5).Id));
        Assert.Single((IReadOnlyCollection<int>)tree.Grants);
        tree.Toggle(Node(5).Id, false);
        Assert.Single((IReadOnlyCollection<int>)tree.Grants);
        tree.Toggle(Node(1).Id, false);
        Assert.Empty((IReadOnlyCollection<int>)tree.Grants);
        tree.Toggle(Node(5).Id, true);
        Assert.Null((bool?)tree.Checked(Node(1).Id));
        tree.Toggle(Node(1).Id, true);
        Assert.Single((IReadOnlyCollection<int>)tree.Grants);
    }
}
