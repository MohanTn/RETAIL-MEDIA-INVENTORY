using Microsoft.AspNetCore.Mvc;
using RetailMedia.AvailabilityEngine.Api.Filters;
using RetailMedia.AvailabilityEngine.Core.Domain.ValueObjects;
using RetailMedia.AvailabilityEngine.Core.Interfaces.Services;

namespace RetailMedia.AvailabilityEngine.Api.Controllers;

[ApiController]
[RequireScope("read:insights")]
public class InsightsController : ControllerBase
{
    private readonly IInsightsService _insightsService;

    public InsightsController(IInsightsService insightsService) => _insightsService = insightsService;

    /// <summary>Get store-level insights.</summary>
    [HttpGet("api/v1/stores/{storeId:guid}/insights")]
    public async Task<IActionResult> GetStoreInsights(
        Guid storeId,
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        CancellationToken ct)
    {
        var period = ResolvePeriod(startDate, endDate);
        try
        {
            var insights = await _insightsService.GetStoreInsightsAsync(storeId, period, ct);
            return Ok(insights);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    /// <summary>Get network-level insights.</summary>
    [HttpGet("api/v1/network/insights")]
    public async Task<IActionResult> GetNetworkInsights(
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        CancellationToken ct)
    {
        var period = ResolvePeriod(startDate, endDate);
        var insights = await _insightsService.GetNetworkInsightsAsync(period, ct);
        return Ok(insights);
    }

    private static DateRange ResolvePeriod(DateOnly? start, DateOnly? end)
    {
        if (start.HasValue && end.HasValue) return new DateRange(start.Value, end.Value);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        return new DateRange(today.AddMonths(-1), today);
    }
}
