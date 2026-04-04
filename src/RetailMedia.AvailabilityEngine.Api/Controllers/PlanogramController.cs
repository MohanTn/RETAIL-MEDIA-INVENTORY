using Microsoft.AspNetCore.Mvc;
using RetailMedia.AvailabilityEngine.Api.Filters;
using RetailMedia.AvailabilityEngine.Core.Domain.ValueObjects;
using RetailMedia.AvailabilityEngine.Core.Interfaces.Services;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace RetailMedia.AvailabilityEngine.Api.Controllers;

[ApiController]
[Route("api/v1/stores")]
[RequireScope("read:availability")]
public class PlanogramController : ControllerBase
{
    private readonly IPlanogramService _planogramService;

    public PlanogramController(IPlanogramService planogramService) => _planogramService = planogramService;

    /// <summary>Get planogram data for a store.</summary>
    [HttpGet("{storeId:guid}/planogram")]
    [ResponseCache(NoStore = true)]
    public async Task<IActionResult> GetPlanogram(
        Guid storeId,
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        CancellationToken ct)
    {
        var dateRange = (startDate.HasValue && endDate.HasValue)
            ? new DateRange(startDate.Value, endDate.Value)
            : DateRange.CurrentWeek();

        if (dateRange.DurationDays > 365)
            return BadRequest(new ProblemDetails { Title = "Invalid Date Range", Status = 400, Detail = "Date range cannot exceed 365 days." });

        try
        {
            var response = await _planogramService.GetPlanogramAsync(storeId, dateRange, ct);

            var etag = ComputeETag(storeId, response.AssembledAt);
            if (Request.Headers.IfNoneMatch == etag)
                return StatusCode(304);

            Response.Headers.ETag = etag;
            return Ok(response);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    private static string ComputeETag(Guid storeId, DateTimeOffset lastModified)
    {
        var input = $"{storeId}:{lastModified:O}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return $"\"{Convert.ToHexString(hash)[..16]}\"";
    }
}
