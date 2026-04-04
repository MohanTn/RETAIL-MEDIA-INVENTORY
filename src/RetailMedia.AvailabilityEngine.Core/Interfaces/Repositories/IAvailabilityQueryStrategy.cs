using RetailMedia.AvailabilityEngine.Core.Domain.ValueObjects;

namespace RetailMedia.AvailabilityEngine.Core.Interfaces.Repositories;

public class PlacementAvailabilityData
{
    public Guid PlacementId { get; set; }
    public int MaxConcurrentBookings { get; set; }
    public int OverlappingBookingCount { get; set; }
}

public interface IAvailabilityQueryStrategy
{
    Task<PlacementAvailabilityData?> QuerySingleAsync(Guid tenantId, Guid placementId, DateRange dateRange, CancellationToken ct = default);
    Task<IReadOnlyList<PlacementAvailabilityData>> QueryBulkAsync(Guid tenantId, IReadOnlyList<Guid> placementIds, DateRange dateRange, CancellationToken ct = default);
}
