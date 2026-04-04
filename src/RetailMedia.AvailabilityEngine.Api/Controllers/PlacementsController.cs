using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RetailMedia.AvailabilityEngine.Api.DTOs;
using RetailMedia.AvailabilityEngine.Api.Filters;
using RetailMedia.AvailabilityEngine.Core.Domain.Entities;
using RetailMedia.AvailabilityEngine.Core.Domain.Exceptions;
using RetailMedia.AvailabilityEngine.Core.Domain.ValueObjects;
using RetailMedia.AvailabilityEngine.Core.Interfaces.Services;
using RetailMedia.AvailabilityEngine.EntityFramework;

namespace RetailMedia.AvailabilityEngine.Api.Controllers;

[ApiController]
[Route("api/v1")]
public class PlacementsController : ControllerBase
{
    private readonly AvailabilityDbContext _db;
    private readonly IPlacementTypeService _placementTypeService;
    private readonly ITenantContext _tenantContext;

    public PlacementsController(AvailabilityDbContext db, IPlacementTypeService placementTypeService, ITenantContext tenantContext)
    {
        _db = db;
        _placementTypeService = placementTypeService;
        _tenantContext = tenantContext;
    }

    // --- Placement Types ---

    /// <summary>Create a placement type.</summary>
    [HttpPost("placement-types")]
    [RequireScope("admin:inventory")]
    public async Task<IActionResult> CreatePlacementType([FromBody] CreatePlacementTypeRequest request, CancellationToken ct)
    {
        var type = await _placementTypeService.CreatePlacementTypeAsync(request.MachineName, request.DisplayName, ct);
        return CreatedAtAction(nameof(GetPlacementTypes), new { }, type);
    }

    /// <summary>List placement types.</summary>
    [HttpGet("placement-types")]
    [RequireScope("read:availability")]
    public async Task<IActionResult> GetPlacementTypes(CancellationToken ct)
    {
        var types = await _placementTypeService.GetAllTypesAsync(ct);
        return Ok(types);
    }

    /// <summary>Create a placement type variant.</summary>
    [HttpPost("placement-types/{typeId:guid}/variants")]
    [RequireScope("admin:inventory")]
    public async Task<IActionResult> CreateVariant(Guid typeId, [FromBody] CreateVariantRequest request, CancellationToken ct)
    {
        var variant = await _placementTypeService.CreateVariantAsync(typeId, request.MachineName, request.DisplayName, ct);
        return CreatedAtAction(nameof(GetPlacementTypes), new { }, variant);
    }

    /// <summary>Update a variant.</summary>
    [HttpPatch("placement-types/{typeId:guid}/variants/{variantId:guid}")]
    [RequireScope("admin:inventory")]
    public async Task<IActionResult> UpdateVariant(Guid variantId, [FromBody] UpdateVariantRequest request, CancellationToken ct)
    {
        var variant = await _placementTypeService.UpdateVariantAsync(variantId, request.DisplayName, ct);
        return Ok(variant);
    }

    /// <summary>Deprecate a variant.</summary>
    [HttpDelete("placement-types/{typeId:guid}/variants/{variantId:guid}")]
    [RequireScope("admin:inventory")]
    public async Task<IActionResult> DeprecateVariant(Guid variantId, CancellationToken ct)
    {
        try
        {
            await _placementTypeService.DeprecateVariantAsync(variantId, ct);
            return NoContent();
        }
        catch (ActivePlacementsExistException ex)
        {
            return Conflict(new ProblemDetails { Title = "ActivePlacementsExist", Status = 409, Detail = ex.Message });
        }
    }

    // --- Placements ---

    /// <summary>Create a placement.</summary>
    [HttpPost("placements")]
    [RequireScope("admin:inventory")]
    public async Task<IActionResult> CreatePlacement([FromBody] CreatePlacementRequest request, CancellationToken ct)
    {
        GridPosition? gridPos = null;
        if (request.GridX.HasValue && request.GridY.HasValue && request.GridWidth.HasValue && request.GridHeight.HasValue)
            gridPos = new GridPosition(request.GridX.Value, request.GridY.Value, request.GridWidth.Value, request.GridHeight.Value);

        var placement = new Placement
        {
            TenantId = _tenantContext.TenantId,
            StoreHierarchyNodeId = request.StoreHierarchyNodeId,
            PlacementVariantId = request.PlacementVariantId,
            Name = request.Name,
            ExternalId = request.ExternalId,
            MaxConcurrentBookings = request.MaxConcurrentBookings,
            GridPosition = gridPos
        };
        _db.Placements.Add(placement);
        await _db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetPlacement), new { placementId = placement.Id }, placement);
    }

    /// <summary>Get a placement.</summary>
    [HttpGet("placements/{placementId:guid}")]
    [RequireScope("read:availability")]
    public async Task<IActionResult> GetPlacement(Guid placementId, CancellationToken ct)
    {
        var p = await _db.Placements.FirstOrDefaultAsync(p => p.Id == placementId && p.TenantId == _tenantContext.TenantId, ct);
        if (p == null) return NotFound();
        return Ok(p);
    }

    /// <summary>Archive a placement.</summary>
    [HttpDelete("placements/{placementId:guid}")]
    [RequireScope("admin:inventory")]
    public async Task<IActionResult> ArchivePlacement(Guid placementId, CancellationToken ct)
    {
        var p = await _db.Placements.FirstOrDefaultAsync(p => p.Id == placementId && p.TenantId == _tenantContext.TenantId, ct);
        if (p == null) return NotFound();
        p.IsArchived = true;
        await _db.SaveChangesAsync(ct);
        return Ok(p);
    }
}
