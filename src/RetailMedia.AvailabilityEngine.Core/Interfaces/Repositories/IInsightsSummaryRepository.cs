using RetailMedia.AvailabilityEngine.Core.Domain.ValueObjects;
using RetailMedia.AvailabilityEngine.Core.Models;

namespace RetailMedia.AvailabilityEngine.Core.Interfaces.Repositories;

public interface IInsightsSummaryRepository
{
    Task<List<CategoryUtilisation>> GetCategoryUtilisationAsync(Guid tenantId, Guid storeId, DateRange period, CancellationToken ct = default);
    Task<List<UnderUtilisedPlacement>> GetTopUnderUtilisedAsync(Guid tenantId, Guid storeId, DateRange period, int top = 10, CancellationToken ct = default);
    Task<decimal> GetBookingFillRateAsync(Guid tenantId, Guid storeId, DateRange period, CancellationToken ct = default);
    Task<List<StoreInsightsSummary>> GetNetworkSummaryAsync(Guid tenantId, DateRange period, CancellationToken ct = default);
    Task TriggerRefreshAsync(Guid tenantId, CancellationToken ct = default);
}
