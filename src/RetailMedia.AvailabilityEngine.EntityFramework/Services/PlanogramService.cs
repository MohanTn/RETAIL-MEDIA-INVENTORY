using Microsoft.EntityFrameworkCore;
using RetailMedia.AvailabilityEngine.Core.Domain.Entities;
using RetailMedia.AvailabilityEngine.Core.Domain.ValueObjects;
using RetailMedia.AvailabilityEngine.Core.Interfaces.Services;
using RetailMedia.AvailabilityEngine.Core.Models;

namespace RetailMedia.AvailabilityEngine.EntityFramework.Services;

public class PlanogramService : IPlanogramService
{
    private readonly AvailabilityDbContext _db;
    private readonly IAvailabilityEngine _availabilityEngine;
    private readonly ITenantContext _tenantContext;

    public PlanogramService(AvailabilityDbContext db, IAvailabilityEngine availabilityEngine, ITenantContext tenantContext)
    {
        _db = db;
        _availabilityEngine = availabilityEngine;
        _tenantContext = tenantContext;
    }

    public async Task<PlanogramResponse> GetPlanogramAsync(Guid storeId, DateRange dateRange, CancellationToken ct = default)
    {
        var store = await _db.Stores
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == storeId && s.TenantId == _tenantContext.TenantId, ct)
            ?? throw new KeyNotFoundException($"Store {storeId} not found.");

        // Get all nodes with their ancestor paths — single query
        var nodes = await _db.StoreHierarchyNodes
            .AsNoTracking()
            .Where(n => n.StoreId == storeId && n.TenantId == _tenantContext.TenantId)
            .ToDictionaryAsync(n => n.Id, ct);

        // Get all placements with variants — single query
        var placements = await _db.Placements
            .AsNoTracking()
            .Include(p => p.Variant)
            .ThenInclude(v => v.PlacementType)
            .Where(p => p.HierarchyNode.StoreId == storeId && p.TenantId == _tenantContext.TenantId)
            .ToListAsync(ct);

        // Bulk availability — single DB round-trip
        var placementIds = placements.Select(p => p.Id).ToList();
        var availability = await _availabilityEngine.GetBulkAvailabilityAsync(placementIds, dateRange, ct);
        var availabilityMap = availability.ToDictionary(a => a.PlacementId);

        var summaries = placements.Select(p =>
        {
            var avail = availabilityMap.GetValueOrDefault(p.Id);
            var categoryPath = BuildCategoryPath(p.StoreHierarchyNodeId, nodes);
            var bookedPct = avail != null && avail.MaxConcurrentBookings > 0
                ? Math.Round((decimal)avail.BookedCount / avail.MaxConcurrentBookings * 100, 1)
                : 0m;

            return new PlacementSummary
            {
                Id = p.Id,
                Name = p.Name,
                PlacementTypeName = p.Variant.PlacementType.DisplayName,
                VariantName = p.Variant.DisplayName,
                GridPosition = p.GridPosition,
                CategoryPath = categoryPath,
                AvailabilityStatus = avail?.Status ?? AvailabilityStatus.Available,
                BookedPct = bookedPct,
                IsArchived = p.IsArchived
            };
        }).ToList();

        return new PlanogramResponse
        {
            StoreId = store.Id,
            StoreName = store.Name,
            GridWidth = store.GridWidth,
            GridHeight = store.GridHeight,
            QueryPeriod = dateRange,
            Placements = summaries,
            AssembledAt = DateTimeOffset.UtcNow
        };
    }

    private static string[] BuildCategoryPath(Guid nodeId, Dictionary<Guid, StoreHierarchyNode> nodes)
    {
        if (!nodes.TryGetValue(nodeId, out var node)) return Array.Empty<string>();
        return node.MaterialisedPath.Split('/', StringSplitOptions.RemoveEmptyEntries);
    }
}
