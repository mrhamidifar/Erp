using Erp.Domain.Security;

namespace Erp.Application.Security;

public interface IPermissionNodeStore
{
    Task<IReadOnlyList<PermissionNode>> LoadAsync(CancellationToken ct);
    Task<bool> IsActionAsync(string code, CancellationToken ct);
    Task ExecuteAsync(Func<CancellationToken, Task> operation, CancellationToken ct);
    void Add(PermissionNode node);
    Task SaveAsync(CancellationToken ct);
}

/// <summary>
/// Owns permission-key maintenance: keys are stored columns recalculated for a node and its whole subtree
/// inside one serializable transaction, with cycle and fixed-depth checks.
/// </summary>
public sealed class PermissionNodeService(IPermissionNodeStore store)
{
    public Task MoveAsync(int id, int? parentId, CancellationToken ct = default) => store.ExecuteAsync(async token =>
    {
        var nodes = await store.LoadAsync(token);
        var node = nodes.Single(x => x.Id == id);
        var parent = parentId is null ? null : nodes.Single(x => x.Id == parentId);
        if (parent is not null && (parent.Id == id || parent.Key.StartsWith(node.Key + ".", StringComparison.Ordinal)))
        {
            throw new ArgumentException("A node cannot be moved under itself or under one of its descendants.", nameof(parentId));
        }

        if ((parent?.Depth ?? 0) + 1 != node.Depth)
        {
            throw new ArgumentException("Moving a node must preserve its kind and depth.", nameof(parentId));
        }

        if (nodes.Any(x => x.Id != id && x.ParentId == parentId && x.Code == node.Code))
        {
            throw new ArgumentException("A sibling with the same code already exists.", nameof(parentId));
        }

        Rekey(nodes, node, parent is null ? node.Code : parent.Key + "." + node.Code);
        node.ParentId = parentId;
        await store.SaveAsync(token);
    }, ct);

    public Task RenameAsync(int id, string code, CancellationToken ct = default) => store.ExecuteAsync(async token =>
    {
        var nodes = await store.LoadAsync(token);
        var node = nodes.Single(x => x.Id == id);
        RenameNode(nodes, node, code, await IsActionAsync(node, code, token));
        await store.SaveAsync(token);
    }, ct);

    /// <summary>
    /// Updates code (with subtree rekeying when changed) and title in one owned serializable transaction.
    /// Validation happens before any key/title mutation so a rejected title cannot leave a partial rename.
    /// </summary>
    public async Task<PermissionNode> UpdateAsync(int id, string code, string title, CancellationToken ct = default)
    {
        PermissionNode? result = null;
        await store.ExecuteAsync(async token =>
        {
            var nextTitle = title?.Trim() ?? "";
            if (nextTitle.Length == 0)
            {
                throw new ArgumentException("Title is required.", nameof(title));
            }

            var nodes = await store.LoadAsync(token);
            var node = nodes.SingleOrDefault(x => x.Id == id) ?? throw new KeyNotFoundException("Permission node not found.");
            if (!string.Equals(node.Code, code, StringComparison.Ordinal))
            {
                var isAction = await IsActionAsync(node, code, token);
                RenameNode(nodes, node, code, isAction);
            }

            node.Title = nextTitle;
            await store.SaveAsync(token);
            result = node;
        }, ct);
        return result!;
    }

    private async Task<bool> IsActionAsync(PermissionNode node, string code, CancellationToken token) =>
        node.Depth != NodeKindIds.Action || await store.IsActionAsync(code, token);

    private static void RenameNode(IReadOnlyList<PermissionNode> nodes, PermissionNode node, string code, bool actionExists)
    {
        if (!PermissionKey.IsValidCode(code))
        {
            throw new ArgumentException("Codes must be lowercase snake_case using [a-z0-9_].", nameof(code));
        }

        if (nodes.Any(x => x.Id != node.Id && x.ParentId == node.ParentId && x.Code == code))
        {
            throw new ArgumentException("A sibling with the same code already exists.", nameof(code));
        }

        if (node.Depth == NodeKindIds.Action && !actionExists)
        {
            throw new ArgumentException("Action nodes must use a code from the action catalog.", nameof(code));
        }

        var parent = node.ParentId is null ? null : nodes.Single(x => x.Id == node.ParentId);
        Rekey(nodes, node, parent is null ? code : parent.Key + "." + code);
        node.Code = code;
    }

    public async Task<PermissionNode> CreateAsync(int? parentId, string code, string title, CancellationToken ct = default)
    {
        PermissionNode? result = null;
        await store.ExecuteAsync(async token =>
        {
            var nodes = await store.LoadAsync(token);
            var parent = parentId is null ? null : nodes.Single(x => x.Id == parentId);
            var depth = (parent?.Depth ?? 0) + 1;
            if (!PermissionKey.IsValidCode(code))
            {
                throw new ArgumentException("Codes must be lowercase snake_case using [a-z0-9_].", nameof(code));
            }

            if (depth > NodeKindIds.MaxDepth)
            {
                throw new ArgumentException("The permission hierarchy is fixed at five levels; actions cannot have children.", nameof(parentId));
            }

            var key = parent is null ? code : parent.Key + "." + code;
            if (key.Length > 400)
            {
                throw new ArgumentException("The permission key exceeds 400 characters.", nameof(code));
            }

            if (nodes.Any(x => x.ParentId == parentId && x.Code == code))
            {
                throw new ArgumentException("A sibling with the same code already exists.", nameof(code));
            }

            if (depth == NodeKindIds.Action && !await store.IsActionAsync(code, token))
            {
                throw new ArgumentException("Action nodes must use a code from the action catalog.", nameof(code));
            }

            result = new PermissionNode
            {
                ParentId = parentId,
                Code = code,
                Title = title,
                Key = key,
                Depth = depth,
                NodeKindId = NodeKindIds.FromDepth(depth),
                SortOrder = nodes.Count(x => x.ParentId == parentId)
            };
            store.Add(result);

            if (depth == NodeKindIds.Page)
            {
                await store.SaveAsync(token);
                store.Add(new PermissionNode
                {
                    ParentId = result.Id,
                    Code = "main",
                    Title = "اصلی",
                    Key = key + ".main",
                    Depth = NodeKindIds.PageContent,
                    NodeKindId = NodeKindIds.PageContent,
                    SortOrder = 0
                });
            }

            await store.SaveAsync(token);
        }, ct);
        return result!;
    }

    private static void Rekey(IReadOnlyList<PermissionNode> nodes, PermissionNode node, string newKey)
    {
        if (newKey.Length > 400)
        {
            throw new ArgumentException("The permission key exceeds 400 characters.");
        }

        var oldKey = node.Key;
        var rekeyed = nodes
            .Where(x => x.Id == node.Id || x.Key.StartsWith(oldKey + ".", StringComparison.Ordinal))
            .Select(x => (Node: x, Key: newKey + x.Key[oldKey.Length..]))
            .ToList();
        if (rekeyed.Any(x => x.Key.Length > 400))
        {
            throw new ArgumentException("The permission key exceeds 400 characters.");
        }

        foreach (var change in rekeyed)
        {
            change.Node.Key = change.Key;
        }
    }
}
