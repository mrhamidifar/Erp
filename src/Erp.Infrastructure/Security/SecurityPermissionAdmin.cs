using Erp.Application.Security;
using Erp.Contracts.Security;
using Erp.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Erp.Infrastructure.Security;

/// <summary>Focused collaborator for permission-node maintenance and role grants.</summary>
public sealed class SecurityPermissionAdmin(SecurityDbContext db, PermissionNodeService nodes)
{
    public async Task<IReadOnlyList<NodeKindDto>> ListKindsAsync(CancellationToken ct = default) =>
        await db.NodeKinds.AsNoTracking().OrderBy(x => x.Depth).Select(x => new NodeKindDto(x.Id, x.Code, x.Title, x.Depth)).ToListAsync(ct);

    public async Task<IReadOnlyList<ActionCatalogDto>> ListActionsAsync(CancellationToken ct = default) =>
        await db.Actions.AsNoTracking().OrderBy(x => x.SortOrder).Select(x => new ActionCatalogDto(x.Id, x.Code, x.Title, x.SortOrder)).ToListAsync(ct);

    public async Task<IReadOnlyList<PermissionNodeDto>> ListNodesAsync(CancellationToken ct = default)
    {
        var kinds = await KindMapAsync(ct);
        var all = await db.PermissionNodes.AsNoTracking().OrderBy(x => x.Key).ToListAsync(ct);
        return all.Select(x => Map(x, kinds)).ToList();
    }

    public async Task<PermissionNodeDto> CreateNodeAsync(CreateNodeRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var created = await nodes.CreateAsync(request.ParentId, request.Code ?? "", request.Title ?? "", ct);
        var kinds = await KindMapAsync(ct);
        return Map(created, kinds);
    }

    public async Task<PermissionNodeDto> UpdateNodeAsync(int id, UpdateNodeRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var updated = await nodes.UpdateAsync(id, request.Code ?? "", request.Title ?? "", ct);
        var kinds = await KindMapAsync(ct);
        return Map(updated, kinds);
    }

    public async Task<PermissionNodeDto> MoveNodeAsync(int id, MoveNodeRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        await nodes.MoveAsync(id, request.ParentId, ct);
        var node = await db.PermissionNodes.AsNoTracking().SingleAsync(x => x.Id == id, ct);
        var kinds = await KindMapAsync(ct);
        return Map(node, kinds);
    }

    public async Task DeactivateNodeAsync(int id, CancellationToken ct = default)
    {
        var node = await db.PermissionNodes.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new KeyNotFoundException("Permission node not found.");
        if (!node.IsActive)
        {
            return;
        }

        node.IsActive = false;
        await db.SaveChangesAsync(ct);
    }

    public async Task<RolePermissionsResponse> GetRolePermissionsAsync(int roleId, CancellationToken ct = default)
    {
        if (!await db.Roles.AnyAsync(x => x.Id == roleId, ct))
        {
            throw new KeyNotFoundException("Role not found.");
        }

        var nodeIds = await db.RolePermissions.AsNoTracking().Where(x => x.RoleId == roleId).Select(x => x.NodeId).OrderBy(x => x).ToListAsync(ct);
        return new RolePermissionsResponse(roleId, nodeIds);
    }

    public Task<RolePermissionsResponse> SetRolePermissionsAsync(int roleId, UpdateRolePermissionsRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return SecurityAdminDb.InTransactionAsync(db, async token =>
        {
            if (!await db.Roles.AnyAsync(x => x.Id == roleId, token))
            {
                throw new KeyNotFoundException("Role not found.");
            }

            var ids = (request.NodeIds ?? []).Distinct().ToList();
            var existingCount = await db.PermissionNodes.CountAsync(x => ids.Contains(x.Id), token);
            if (existingCount != ids.Count)
            {
                throw new ArgumentException("One or more permission nodes do not exist.");
            }

            var current = await db.RolePermissions.Where(x => x.RoleId == roleId).ToListAsync(token);
            db.RolePermissions.RemoveRange(current.Where(x => !ids.Contains(x.NodeId)));
            var retained = current.Select(x => x.NodeId).ToHashSet();
            db.RolePermissions.AddRange(ids.Where(nodeId => !retained.Contains(nodeId)).Select(nodeId => new RolePermission { RoleId = roleId, NodeId = nodeId }));
            await db.SaveChangesAsync(token);
            return new RolePermissionsResponse(roleId, ids.Order().ToList());
        }, ct);
    }

    private async Task<Dictionary<int, string>> KindMapAsync(CancellationToken ct) =>
        await db.NodeKinds.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Code, ct);

    private static PermissionNodeDto Map(PermissionNode node, IReadOnlyDictionary<int, string> kinds) => new(
        node.Id,
        node.ParentId,
        node.NodeKindId,
        kinds.GetValueOrDefault(node.NodeKindId, ""),
        node.Code,
        node.Title,
        node.SortOrder,
        node.IsActive,
        node.Key,
        node.Depth);
}
