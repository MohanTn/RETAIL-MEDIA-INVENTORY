using Microsoft.EntityFrameworkCore;
using RetailMedia.AvailabilityEngine.Core.Domain.Entities;
using RetailMedia.AvailabilityEngine.Core.Domain.ValueObjects;
using RetailMedia.AvailabilityEngine.Core.Interfaces.Repositories;
using RetailMedia.AvailabilityEngine.Core.Interfaces.Services;
using RetailMedia.AvailabilityEngine.Core.Models;

namespace RetailMedia.AvailabilityEngine.EntityFramework.Services;

public class InsightsService : IInsightsService
{
    private readonly AvailabilityDbContext _db;
    private readonly IInsightsSummaryRepository _summaryRepo;
    private readonly ITenantContext _tenantContext;

    public InsightsService(AvailabilityDbContext db, IInsightsSummaryRepository summaryRepo, ITenantContext tenantContext)
    {
        _db = db;
        _summaryRepo = summaryRepo;
        _tenantContext = tenantContext;
    }

    public async Task<StoreInsightsResponse> GetStoreInsightsAsync(Guid storeId, DateRange period, CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId;

        var utilisationTask = _summaryRepo.GetCategoryUtilisationAsync(tenantId, storeId, period, ct);
        var underUtilisedTask = _summaryRepo.GetTopUnderUtilisedAsync(tenantId, storeId, period, 10, ct);
        var fillRateTask = _summaryRepo.GetBookingFillRateAsync(tenantId, storeId, period, ct);

        await Task.WhenAll(utilisationTask, underUtilisedTask, fillRateTask);

        return new StoreInsightsResponse
        {
            StoreId = storeId,
            Period = period,
            UtilisationByCategory = await utilisationTask,
            TopUnderUtilisedPlacements = await underUtilisedTask,
            BookingFillRate = await fillRateTask,
            DataFreshnessAt = DateTimeOffset.UtcNow
        };
    }

    public async Task<NetworkInsightsResponse> GetNetworkInsightsAsync(DateRange period, CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId;
        var storeSummaries = await _summaryRepo.GetNetworkSummaryAsync(tenantId, period, ct);
        var totalBookings = await _db.Bookings
            .CountAsync(b => b.TenantId == tenantId &&
                b.Status == BookingStatus.Active &&
                EF.Property<DateOnly>(b.DateRange, "StartDate") <= period.EndDate &&
                EF.Property<DateOnly>(b.DateRange, "EndDate") >= period.StartDate, ct);

        var totalPlacements = await _db.Placements
            .CountAsync(p => p.TenantId == tenantId && !p.IsArchived, ct);

        var overallPct = storeSummaries.Any()
            ? Math.Round(storeSummaries.Average(s => s.UtilisationPct), 1)
            : 0m;

        return new NetworkInsightsResponse
        {
            TenantId = tenantId,
            Period = period,
            OverallUtilisationPct = overallPct,
            TotalPlacements = totalPlacements,
            TotalBookings = totalBookings,
            TopStores = storeSummaries.OrderByDescending(s => s.UtilisationPct).Take(10).ToList(),
            DataFreshnessAt = DateTimeOffset.UtcNow
        };
    }
}
