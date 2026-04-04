using RetailMedia.AvailabilityEngine.Core.Domain.ValueObjects;
using RetailMedia.AvailabilityEngine.Core.Models;

namespace RetailMedia.AvailabilityEngine.Core.Interfaces.Services;

public interface IPlanogramService
{
    Task<PlanogramResponse> GetPlanogramAsync(Guid storeId, DateRange dateRange, CancellationToken ct = default);
}
