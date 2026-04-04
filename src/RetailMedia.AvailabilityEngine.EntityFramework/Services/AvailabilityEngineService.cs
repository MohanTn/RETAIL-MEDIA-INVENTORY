using RetailMedia.AvailabilityEngine.Core.Domain.ValueObjects;
using RetailMedia.AvailabilityEngine.Core.Interfaces.Repositories;
using RetailMedia.AvailabilityEngine.Core.Interfaces.Services;
using RetailMedia.AvailabilityEngine.Core.Models;

namespace RetailMedia.AvailabilityEngine.EntityFramework.Services;

public class AvailabilityEngineService : IAvailabilityEngine
{
    private readonly IAvailabilityQueryStrategy _strategy;
    private readonly ITenantContext _tenantContext;

    public AvailabilityEngineService(IAvailabilityQueryStrategy strategy, ITenantContext tenantContext)
    {
        _strategy = strategy;
        _tenantContext = tenantContext;
    }

    public async Task<AvailabilityResult> GetAvailabilityAsync(Guid placementId, DateRange dateRange, CancellationToken ct = default)
    {
        var data = await _strategy.QuerySingleAsync(_tenantContext.TenantId, placementId, dateRange, ct);
        if (data == null)
            throw new KeyNotFoundException($"Placement {placementId} not found.");
        return MapResult(data);
    }

    public async Task<IReadOnlyList<AvailabilityResult>> GetBulkAvailabilityAsync(IReadOnlyList<Guid> placementIds, DateRange dateRange, CancellationToken ct = default)
    {
        var dataItems = await _strategy.QueryBulkAsync(_tenantContext.TenantId, placementIds, dateRange, ct);
        return dataItems.Select(MapResult).ToList();
    }

    private static AvailabilityResult MapResult(PlacementAvailabilityData data)
    {
        var status = data.OverlappingBookingCount >= data.MaxConcurrentBookings
            ? AvailabilityStatus.FullyBooked
            : data.OverlappingBookingCount > 0
                ? AvailabilityStatus.PartiallyBooked
                : AvailabilityStatus.Available;

        return new AvailabilityResult
        {
            PlacementId = data.PlacementId,
            Status = status,
            MaxConcurrentBookings = data.MaxConcurrentBookings,
            BookedCount = data.OverlappingBookingCount,
            QueriedAt = DateTimeOffset.UtcNow
        };
    }
}
