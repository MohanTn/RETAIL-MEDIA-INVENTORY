using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RetailMedia.AvailabilityEngine.EntityFramework;

namespace RetailMedia.AvailabilityEngine.Api.Controllers;

[ApiController]
[Route("health")]
public class HealthController : ControllerBase
{
    private readonly AvailabilityDbContext _db;

    public HealthController(AvailabilityDbContext db) => _db = db;

    /// <summary>Basic liveness check.</summary>
    [HttpGet]
    public IActionResult GetHealth() => Ok(new { status = "healthy" });

    /// <summary>Readiness check — verifies DB connectivity.</summary>
    [HttpGet("ready")]
    public async Task<IActionResult> GetReady(CancellationToken ct)
    {
        try
        {
            await _db.Database.ExecuteSqlRawAsync("SELECT 1", ct);
            return Ok(new { status = "ready" });
        }
        catch
        {
            return StatusCode(503, new { status = "unavailable", detail = "Database is not reachable." });
        }
    }
}
