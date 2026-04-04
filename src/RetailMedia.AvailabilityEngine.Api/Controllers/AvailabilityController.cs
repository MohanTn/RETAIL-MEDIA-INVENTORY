using Microsoft.AspNetCore.Mvc;
using RetailMedia.AvailabilityEngine.Api.DTOs;
using RetailMedia.AvailabilityEngine.Api.Filters;
using RetailMedia.AvailabilityEngine.Core.Domain.ValueObjects;
using RetailMedia.AvailabilityEngine.Core.Interfaces.Services;
using RetailMedia.AvailabilityEngine.Core.Models;

namespace RetailMedia.AvailabilityEngine.Api.Controllers;

[ApiController]
[Route("api/v1")]
[RequireScope("read:availability")]
public class AvailabilityController : ControllerBase
{
    private readonly IAvailabilityEngine _engine;

    public AvailabilityController(IAvailabilityEngine engine) => _engine = engine;

    /// <summary>Query availability for a single placement.</summary>
    [HttpGet("availability")]
    [ProducesResponseType(typeof(AvailabilityResponse), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<IActionResult> GetAvailability(
        [FromQuery] Guid placementId,
        [FromQuery] DateOnly startDate,
        [FromQuery] DateOnly endDate,
        CancellationToken ct)
    {
        if (!ValidateDateRange(startDate, endDate, out var error))
            return BadRequest(new ProblemDetails { Title = "Invalid Date Range", Status = 400, Detail = error });

        var result = await _engine.GetAvailabilityAsync(placementId, new DateRange(startDate, endDate), ct);
        return Ok(MapToResponse(result));
    }

    /// <summary>Query availability for multiple placements in one request.</summary>
    [HttpPost("availability/bulk")]
    [ProducesResponseType(typeof(List<AvailabilityResponse>), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 400)]
    public async Task<IActionResult> GetBulkAvailability([FromBody] BulkAvailabilityRequest request, CancellationToken ct)
    {
        if (request.PlacementIds.Count > 100)
            return BadRequest(new ProblemDetails { Title = "Too Many Placements", Status = 400, Detail = "Bulk query limited to 100 placements." });

        if (!ValidateDateRange(request.StartDate, request.EndDate, out var error))
            return BadRequest(new ProblemDetails { Title = "Invalid Date Range", Status = 400, Detail = error });

        var results = await _engine.GetBulkAvailabilityAsync(request.PlacementIds, new DateRange(request.StartDate, request.EndDate), ct);
        return Ok(results.Select(MapToResponse));
    }

    private static bool ValidateDateRange(DateOnly start, DateOnly end, out string error)
    {
        error = string.Empty;
        if (start > end) { error = "startDate must be before or equal to endDate."; return false; }
        if (end.DayNumber - start.DayNumber > 365) { error = "Date range cannot exceed 365 days."; return false; }
        if (start.Year < 2000 || end.Year > 2100) { error = "Date range must be between 2000 and 2100."; return false; }
        return true;
    }

    private static AvailabilityResponse MapToResponse(AvailabilityResult r)
        => new(r.PlacementId, r.Status.ToString(), r.MaxConcurrentBookings, r.BookedCount, r.RemainingCapacity, r.QueriedAt);
}
