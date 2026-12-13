using Erp.Application.Security;
using Erp.Domain.Security;

namespace Erp.Application.Tests;

public class PermissionNodeTests
{
    [Fact]
    public async Task Creating_page_creates_main_content_in_same_transaction()
    {
        var store = new NodeStore();
        store.Nodes.Add(new() { Id = 1, Code = "security", Key = "security", Depth = 1, NodeKindId = 1 });
        store.Nodes.Add(new() { Id = 2, ParentId = store.Nodes[0].Id, Code = "users", Key = "security.users", Depth = 2, NodeKindId = 2 });
        var page = await new PermissionNodeService(store).CreateAsync(store.Nodes[1].Id, "list", "Users");
        Assert.Equal("security.users.list", page.Key);
        var content = Assert.Single(store.Nodes, x => x.ParentId == page.Id);
        Assert.Equal("security.users.list.main", content.Key);
        Assert.Equal(4, content.NodeKindId);
        Assert.Equal(2, store.Commits);
    }

    [Fact]
    public async Task Rename_updates_every_descendant_key()
    {
        var store = new NodeStore();
        var service = new PermissionNodeService(store);
        var root = await service.CreateAsync(null, "security", "Security");
        var child = await service.CreateAsync(root.Id, "users", "Users");
        var page = await service.CreateAsync(child.Id, "list", "List");
        await service.RenameAsync(root.Id, "admin");
        Assert.Equal("admin.users.list", page.Key);
        Assert.Contains(store.Nodes, x => x.Key == "admin.users.list.main");
        Assert.Equal(5, store.Commits);
    }

    [Fact]
    public async Task Move_preserves_kind_and_rekeys_subtree()
    {
        var store = new NodeStore();
        var service = new PermissionNodeService(store);
        var a = await service.CreateAsync(null, "a", "A");
        var b = await service.CreateAsync(null, "b", "B");
        var child = await service.CreateAsync(a.Id, "users", "Users");
        var page = await service.CreateAsync(child.Id, "list", "List");
        await service.MoveAsync(child.Id, b.Id);
        Assert.Equal("b.users.list", page.Key);
        Assert.Equal(b.Id, child.ParentId);
        await Assert.ThrowsAsync<ArgumentException>(() => service.MoveAsync(b.Id, page.Id));
        await Assert.ThrowsAsync<ArgumentException>(() => service.MoveAsync(child.Id, page.Id));
    }

    [Theory]
    [InlineData("Upper")]
    [InlineData("a.b")]
    public async Task Create_rejects_invalid_codes(string code)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => new PermissionNodeService(new NodeStore()).CreateAsync(null, code, code));
    }

    [Fact]
    public async Task Actions_must_be_catalogued_and_cannot_have_children()
    {
        var store = new NodeStore();
        var service = new PermissionNodeService(store);
        var root = await service.CreateAsync(null, "a", "A");
        var sub = await service.CreateAsync(root.Id, "b", "B");
        var page = await service.CreateAsync(sub.Id, "c", "C");
        var content = store.Nodes.Single(x => x.ParentId == page.Id);
        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateAsync(content.Id, "unknown", "Unknown"));
        var action = await service.CreateAsync(content.Id, "view", "View");
        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateAsync(action.Id, "view", "View"));
    }

    internal sealed class NodeStore : IPermissionNodeStore
    {
        public List<PermissionNode> Nodes { get; } = [];
        public int Commits { get; private set; }
        public Task<IReadOnlyList<PermissionNode>> LoadAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<PermissionNode>>(Nodes);
        public Task<bool> IsActionAsync(string code, CancellationToken ct) => Task.FromResult(new[] { "view", "edit" }.Contains(code));
        public Task ExecuteAsync(Func<CancellationToken, Task> operation, CancellationToken ct) => operation(ct);
        public void Add(PermissionNode node) { node.Id = Nodes.Count + 1; Nodes.Add(node); }
        public Task SaveAsync(CancellationToken ct) { Commits++; return Task.CompletedTask; }
    }
}
