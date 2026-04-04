using Microsoft.EntityFrameworkCore;
using RetailMedia.AvailabilityEngine.Core.Domain.ValueObjects;
using RetailMedia.AvailabilityEngine.Core.Interfaces.Repositories;

namespace RetailMedia.AvailabilityEngine.EntityFramework.Strategies;

public class PostgreSqlAvailabilityStrategy : IAvailabilityQueryStrategy
{
    private readonly AvailabilityDbContext _db;

    public PostgreSqlAvailabilityStrategy(AvailabilityDbContext db) => _db = db;

    public async Task<PlacementAvailabilityData?> QuerySingleAsync(Guid tenantId, Guid placementId, DateRange dateRange, CancellationToken ct = default)
    {
        var results = await QueryBulkAsync(tenantId, new[] { placementId }, dateRange, ct);
        return results.FirstOrDefault();
    }

    public async Task<IReadOnlyList<PlacementAvailabilityData>> QueryBulkAsync(Guid tenantId, IReadOnlyList<Guid> placementIds, DateRange dateRange, CancellationToken ct = default)
    {
        var startDate = dateRange.StartDate;
        var endDate = dateRange.EndDate;

        var results = await _db.Placements
            .Where(p => p.TenantId == tenantId && placementIds.Contains(p.Id) && !p.IsArchived)
            .Select(p => new PlacementAvailabilityData
            {
                PlacementId = p.Id,
                MaxConcurrentBookings = p.MaxConcurrentBookings,
                OverlappingBookingCount = p.Bookings.Count(b =>
                    b.Status == Core.Domain.Entities.BookingStatus.Active &&
                    EF.Property<DateOnly>(b.DateRange, "StartDate") <= endDate &&
                    EF.Property<DateOnly>(b.DateRange, "EndDate") >= startDate)
            })
            .AsNoTracking()
            .ToListAsync(ct);

        return results;
    }
}
