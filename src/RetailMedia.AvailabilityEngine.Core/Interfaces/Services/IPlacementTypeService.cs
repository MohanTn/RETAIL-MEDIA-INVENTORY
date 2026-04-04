using RetailMedia.AvailabilityEngine.Core.Domain.Entities;

namespace RetailMedia.AvailabilityEngine.Core.Interfaces.Services;

public interface IPlacementTypeService
{
    Task<PlacementType> CreatePlacementTypeAsync(string machineName, string displayName, CancellationToken ct = default);
    Task<PlacementVariant> CreateVariantAsync(Guid placementTypeId, string machineName, string displayName, CancellationToken ct = default);
    Task<PlacementVariant> UpdateVariantAsync(Guid variantId, string displayName, CancellationToken ct = default);
    Task DeprecateVariantAsync(Guid variantId, CancellationToken ct = default);
    Task<IReadOnlyList<PlacementType>> GetAllTypesAsync(CancellationToken ct = default);
}
