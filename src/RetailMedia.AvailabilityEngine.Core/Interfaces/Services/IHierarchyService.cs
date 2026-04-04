using RetailMedia.AvailabilityEngine.Core.Domain.Entities;

namespace RetailMedia.AvailabilityEngine.Core.Interfaces.Services;

public interface IHierarchyService
{
    Task<StoreHierarchyNode> CreateNodeAsync(Guid storeId, Guid? parentNodeId, string name, int sortOrder = 0, CancellationToken ct = default);
    Task<StoreHierarchyNode> UpdateNodeAsync(Guid nodeId, string name, int sortOrder, CancellationToken ct = default);
    Task MoveNodeAsync(Guid nodeId, Guid? newParentId, CancellationToken ct = default);
    Task DeleteNodeAsync(Guid nodeId, bool cascade = false, CancellationToken ct = default);
    Task<StoreHierarchyNode> GetSubtreeAsync(Guid nodeId, CancellationToken ct = default);
    Task<IReadOnlyList<StoreHierarchyNode>> GetAncestorsAsync(Guid nodeId, CancellationToken ct = default);
    Task<IReadOnlyList<StoreHierarchyNode>> GetDescendantsAsync(Guid nodeId, CancellationToken ct = default);
}
