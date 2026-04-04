using RetailMedia.AvailabilityEngine.Core.Domain.ValueObjects;
using RetailMedia.AvailabilityEngine.Core.Models;

namespace RetailMedia.AvailabilityEngine.Core.Interfaces.Services;

public interface IAvailabilityEngine
{
    Task<AvailabilityResult> GetAvailabilityAsync(Guid placementId, DateRange dateRange, CancellationToken ct = default);
    Task<IReadOnlyList<AvailabilityResult>> GetBulkAvailabilityAsync(IReadOnlyList<Guid> placementIds, DateRange dateRange, CancellationToken ct = default);
}
