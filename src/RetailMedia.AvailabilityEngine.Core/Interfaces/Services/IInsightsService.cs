using RetailMedia.AvailabilityEngine.Core.Domain.ValueObjects;
using RetailMedia.AvailabilityEngine.Core.Models;

namespace RetailMedia.AvailabilityEngine.Core.Interfaces.Services;

public interface IInsightsService
{
    Task<StoreInsightsResponse> GetStoreInsightsAsync(Guid storeId, DateRange period, CancellationToken ct = default);
    Task<NetworkInsightsResponse> GetNetworkInsightsAsync(DateRange period, CancellationToken ct = default);
}
