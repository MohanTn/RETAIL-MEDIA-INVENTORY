using Microsoft.EntityFrameworkCore;
using RetailMedia.AvailabilityEngine.Core.Domain.Entities;
using RetailMedia.AvailabilityEngine.Core.Domain.Exceptions;
using RetailMedia.AvailabilityEngine.Core.Interfaces.Services;

namespace RetailMedia.AvailabilityEngine.EntityFramework.Services;

public class HierarchyService : IHierarchyService
{
    private const int MaxDepth = 5;
    private const int MinDepth = 2;
    private readonly AvailabilityDbContext _db;
    private readonly ITenantContext _tenantContext;

    public HierarchyService(AvailabilityDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<StoreHierarchyNode> CreateNodeAsync(Guid storeId, Guid? parentNodeId, string name, int sortOrder = 0, CancellationToken ct = default)
    {
        int depth = 1;
        string materialisedPath;

        if (parentNodeId.HasValue)
        {
            var parent = await GetNodeInTenantAsync(parentNodeId.Value, ct);
            depth = parent.Depth + 1;
            if (depth > MaxDepth)
                throw new HierarchyDepthException(MaxDepth);
            materialisedPath = $"{parent.MaterialisedPath}/{name}";
        }
        else
        {
            materialisedPath = $"/{name}";
        }

        var node = new StoreHierarchyNode
        {
            TenantId = _tenantContext.TenantId,
            StoreId = storeId,
            ParentNodeId = parentNodeId,
            Name = name,
            Depth = depth,
            MaterialisedPath = materialisedPath,
            SortOrder = sortOrder
        };

        _db.StoreHierarchyNodes.Add(node);
        await _db.SaveChangesAsync(ct);
        return node;
    }

    public async Task<StoreHierarchyNode> UpdateNodeAsync(Guid nodeId, string name, int sortOrder, CancellationToken ct = default)
    {
        var node = await GetNodeInTenantAsync(nodeId, ct);
        node.Name = name;
        node.SortOrder = sortOrder;
        await _db.SaveChangesAsync(ct);
        return node;
    }

    public async Task MoveNodeAsync(Guid nodeId, Guid? newParentId, CancellationToken ct = default)
    {
        var node = await GetNodeInTenantAsync(nodeId, ct);

        if (newParentId.HasValue)
        {
            var newParent = await GetNodeInTenantAsync(newParentId.Value, ct);

            // Prevent cycle: check if newParent is a descendant of node
            var descendants = await GetDescendantsAsync(nodeId, ct);
            if (descendants.Any(d => d.Id == newParentId.Value))
                throw new HierarchyCycleException(nodeId, newParentId.Value);

            var newDepth = newParent.Depth + 1;
            if (newDepth > MaxDepth)
                throw new HierarchyDepthException(MaxDepth);

            node.ParentNodeId = newParentId;
            node.Depth = newDepth;
            node.MaterialisedPath = $"{newParent.MaterialisedPath}/{node.Name}";
        }
        else
        {
            node.ParentNodeId = null;
            node.Depth = 1;
            node.MaterialisedPath = $"/{node.Name}";
        }

        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteNodeAsync(Guid nodeId, bool cascade = false, CancellationToken ct = default)
    {
        var node = await GetNodeInTenantAsync(nodeId, ct);

        if (cascade)
        {
            var descendants = await GetDescendantsAsync(nodeId, ct);
            foreach (var d in descendants)
                d.DeletedAt = DateTimeOffset.UtcNow;
        }

        node.DeletedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<StoreHierarchyNode> GetSubtreeAsync(Guid nodeId, CancellationToken ct = default)
    {
        var node = await _db.StoreHierarchyNodes
            .Include(n => n.ChildNodes)
            .FirstOrDefaultAsync(n => n.Id == nodeId && n.TenantId == _tenantContext.TenantId, ct)
            ?? throw new KeyNotFoundException($"Node {nodeId} not found.");
        return node;
    }

    public async Task<IReadOnlyList<StoreHierarchyNode>> GetAncestorsAsync(Guid nodeId, CancellationToken ct = default)
    {
        var node = await GetNodeInTenantAsync(nodeId, ct);
        var pathSegments = node.MaterialisedPath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var ancestors = new List<StoreHierarchyNode>();

        var currentPath = "";
        foreach (var segment in pathSegments[..^1])
        {
            currentPath += $"/{segment}";
            var ancestor = await _db.StoreHierarchyNodes
                .FirstOrDefaultAsync(n => n.MaterialisedPath == currentPath && n.TenantId == _tenantContext.TenantId, ct);
            if (ancestor != null) ancestors.Add(ancestor);
        }

        return ancestors;
    }

    public async Task<IReadOnlyList<StoreHierarchyNode>> GetDescendantsAsync(Guid nodeId, CancellationToken ct = default)
    {
        var node = await GetNodeInTenantAsync(nodeId, ct);
        return await _db.StoreHierarchyNodes
            .Where(n => n.TenantId == _tenantContext.TenantId && n.MaterialisedPath.StartsWith(node.MaterialisedPath + "/"))
            .ToListAsync(ct);
    }

    private async Task<StoreHierarchyNode> GetNodeInTenantAsync(Guid nodeId, CancellationToken ct)
        => await _db.StoreHierarchyNodes
               .FirstOrDefaultAsync(n => n.Id == nodeId && n.TenantId == _tenantContext.TenantId, ct)
           ?? throw new KeyNotFoundException($"Hierarchy node {nodeId} not found.");
}
