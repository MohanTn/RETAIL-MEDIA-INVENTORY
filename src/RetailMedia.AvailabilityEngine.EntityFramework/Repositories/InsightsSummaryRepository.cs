using Microsoft.EntityFrameworkCore;
using RetailMedia.AvailabilityEngine.Core.Domain.Entities;
using RetailMedia.AvailabilityEngine.Core.Domain.ValueObjects;
using RetailMedia.AvailabilityEngine.Core.Interfaces.Repositories;
using RetailMedia.AvailabilityEngine.Core.Models;

namespace RetailMedia.AvailabilityEngine.EntityFramework.Repositories;

public class InsightsSummaryRepository : IInsightsSummaryRepository
{
    private readonly AvailabilityDbContext _db;

    public InsightsSummaryRepository(AvailabilityDbContext db) => _db = db;

    public async Task<List<CategoryUtilisation>> GetCategoryUtilisationAsync(Guid tenantId, Guid storeId, DateRange period, CancellationToken ct = default)
    {
        var startDate = period.StartDate;
        var endDate = period.EndDate;

        var nodes = await _db.StoreHierarchyNodes
            .AsNoTracking()
            .Where(n => n.StoreId == storeId && n.TenantId == tenantId)
            .ToListAsync(ct);

        var result = new List<CategoryUtilisation>();

        foreach (var node in nodes)
        {
            var placements = await _db.Placements
                .Where(p => p.StoreHierarchyNodeId == node.Id && p.TenantId == tenantId && !p.IsArchived)
                .ToListAsync(ct);

            if (!placements.Any()) continue;

            var placementIds = placements.Select(p => p.Id).ToList();
            var totalSlots = placements.Sum(p => p.MaxConcurrentBookings);

            var bookedSlots = await _db.Bookings
                .Where(b =>
                    b.TenantId == tenantId &&
                    placementIds.Contains(b.PlacementId) &&
                    b.Status == BookingStatus.Active &&
                    EF.Property<DateOnly>(b.DateRange, "StartDate") <= endDate &&
                    EF.Property<DateOnly>(b.DateRange, "EndDate") >= startDate)
                .CountAsync(ct);

            result.Add(new CategoryUtilisation
            {
                CategoryId = node.Id,
                CategoryName = node.Name,
                TotalSlots = totalSlots,
                BookedSlots = bookedSlots,
                UtilisationPct = totalSlots > 0 ? Math.Round((decimal)bookedSlots / totalSlots * 100, 1) : 0
            });
        }

        return result;
    }

    public async Task<List<UnderUtilisedPlacement>> GetTopUnderUtilisedAsync(Guid tenantId, Guid storeId, DateRange period, int top = 10, CancellationToken ct = default)
    {
        var startDate = period.StartDate;
        var endDate = period.EndDate;

        var placements = await _db.Placements
            .AsNoTracking()
            .Where(p => p.HierarchyNode.StoreId == storeId && p.TenantId == tenantId && !p.IsArchived)
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.MaxConcurrentBookings,
                BookedCount = p.Bookings.Count(b =>
                    b.Status == BookingStatus.Active &&
                    EF.Property<DateOnly>(b.DateRange, "StartDate") <= endDate &&
                    EF.Property<DateOnly>(b.DateRange, "EndDate") >= startDate)
            })
            .ToListAsync(ct);

        return placements
            .OrderBy(p => (decimal)p.BookedCount / Math.Max(p.MaxConcurrentBookings, 1))
            .Take(top)
            .Select(p => new UnderUtilisedPlacement
            {
                PlacementId = p.Id,
                PlacementName = p.Name,
                RemainingCapacity = p.MaxConcurrentBookings - p.BookedCount,
                UtilisationPct = p.MaxConcurrentBookings > 0 ? Math.Round((decimal)p.BookedCount / p.MaxConcurrentBookings * 100, 1) : 0
            })
            .ToList();
    }

    public async Task<decimal> GetBookingFillRateAsync(Guid tenantId, Guid storeId, DateRange period, CancellationToken ct = default)
    {
        var startDate = period.StartDate;
        var endDate = period.EndDate;

        var totalPlacements = await _db.Placements
            .CountAsync(p => p.HierarchyNode.StoreId == storeId && p.TenantId == tenantId && !p.IsArchived, ct);

        if (totalPlacements == 0) return 0;

        var bookedPlacements = await _db.Placements
            .CountAsync(p =>
                p.HierarchyNode.StoreId == storeId &&
                p.TenantId == tenantId &&
                !p.IsArchived &&
                p.Bookings.Any(b =>
                    b.Status == BookingStatus.Active &&
                    EF.Property<DateOnly>(b.DateRange, "StartDate") <= endDate &&
                    EF.Property<DateOnly>(b.DateRange, "EndDate") >= startDate),
                ct);

        return Math.Round((decimal)bookedPlacements / totalPlacements * 100, 1);
    }

    public async Task<List<StoreInsightsSummary>> GetNetworkSummaryAsync(Guid tenantId, DateRange period, CancellationToken ct = default)
    {
        var startDate = period.StartDate;
        var endDate = period.EndDate;

        var stores = await _db.Stores
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.DeletedAt == null)
            .Select(s => new
            {
                s.Id,
                s.Name,
                Total = s.HierarchyNodes
                    .SelectMany(n => n.Placements)
                    .Count(p => !p.IsArchived),
                Booked = s.HierarchyNodes
                    .SelectMany(n => n.Placements)
                    .Where(p => !p.IsArchived)
                    .SelectMany(p => p.Bookings)
                    .Count(b =>
                        b.Status == BookingStatus.Active &&
                        EF.Property<DateOnly>(b.DateRange, "StartDate") <= endDate &&
                        EF.Property<DateOnly>(b.DateRange, "EndDate") >= startDate)
            })
            .ToListAsync(ct);

        return stores.Select(s => new StoreInsightsSummary
        {
            StoreId = s.Id,
            StoreName = s.Name,
            UtilisationPct = s.Total > 0 ? Math.Round((decimal)s.Booked / s.Total * 100, 1) : 0
        }).ToList();
    }

    public Task TriggerRefreshAsync(Guid tenantId, CancellationToken ct = default)
        => Task.CompletedTask; // No-op for non-PostgreSQL; overridden in PostgreSQL-specific implementation
}
