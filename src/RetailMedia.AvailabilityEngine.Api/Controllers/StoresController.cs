using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RetailMedia.AvailabilityEngine.Api.DTOs;
using RetailMedia.AvailabilityEngine.Api.Filters;
using RetailMedia.AvailabilityEngine.Core.Domain.Entities;
using RetailMedia.AvailabilityEngine.Core.Domain.Exceptions;
using RetailMedia.AvailabilityEngine.Core.Interfaces.Services;
using RetailMedia.AvailabilityEngine.EntityFramework;

namespace RetailMedia.AvailabilityEngine.Api.Controllers;

[ApiController]
[Route("api/v1/stores")]
[RequireScope("admin:inventory")]
public class StoresController : ControllerBase
{
    private readonly AvailabilityDbContext _db;
    private readonly IHierarchyService _hierarchyService;
    private readonly ITenantContext _tenantContext;

    public StoresController(AvailabilityDbContext db, IHierarchyService hierarchyService, ITenantContext tenantContext)
    {
        _db = db;
        _hierarchyService = hierarchyService;
        _tenantContext = tenantContext;
    }

    /// <summary>List all stores (paginated).</summary>
    [HttpGet]
    [RequireScope("read:availability")]
    public async Task<IActionResult> ListStores([FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken ct = default)
    {
        var query = _db.Stores.Where(s => s.TenantId == _tenantContext.TenantId && s.DeletedAt == null);
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(s => s.Name).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return Ok(new PagedResponse<Store>(items, total, page, pageSize));
    }

    /// <summary>Create a store.</summary>
    [HttpPost]
    public async Task<IActionResult> CreateStore([FromBody] CreateStoreRequest request, CancellationToken ct)
    {
        var store = new Store
        {
            TenantId = _tenantContext.TenantId,
            Name = request.Name,
            ExternalId = request.ExternalId,
            GridWidth = request.GridWidth,
            GridHeight = request.GridHeight
        };
        _db.Stores.Add(store);
        await _db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetStore), new { storeId = store.Id }, store);
    }

    /// <summary>Get a store with its root hierarchy node.</summary>
    [HttpGet("{storeId:guid}")]
    [RequireScope("read:availability")]
    public async Task<IActionResult> GetStore(Guid storeId, CancellationToken ct)
    {
        var store = await _db.Stores
            .Include(s => s.HierarchyNodes.Where(n => n.ParentNodeId == null))
            .FirstOrDefaultAsync(s => s.Id == storeId && s.TenantId == _tenantContext.TenantId, ct);

        if (store == null) return NotFound();
        return Ok(store);
    }

    /// <summary>Create a hierarchy node under a store.</summary>
    [HttpPost("{storeId:guid}/hierarchy")]
    public async Task<IActionResult> CreateHierarchyNode(Guid storeId, [FromBody] CreateHierarchyNodeRequest request, CancellationToken ct)
    {
        try
        {
            var node = await _hierarchyService.CreateNodeAsync(storeId, request.ParentNodeId, request.Name, request.SortOrder, ct);
            return CreatedAtAction(nameof(GetHierarchy), new { storeId }, node);
        }
        catch (HierarchyDepthException ex)
        {
            return BadRequest(new ProblemDetails { Title = "HierarchyDepthExceeded", Status = 400, Detail = ex.Message });
        }
    }

    /// <summary>Get full hierarchy tree for a store.</summary>
    [HttpGet("{storeId:guid}/hierarchy")]
    [RequireScope("read:availability")]
    public async Task<IActionResult> GetHierarchy(Guid storeId, CancellationToken ct)
    {
        var nodes = await _db.StoreHierarchyNodes
            .AsNoTracking()
            .Where(n => n.StoreId == storeId && n.TenantId == _tenantContext.TenantId)
            .Include(n => n.ChildNodes)
            .ToListAsync(ct);

        var roots = nodes.Where(n => n.ParentNodeId == null).ToList();
        return Ok(roots);
    }

    /// <summary>Move a hierarchy node.</summary>
    [HttpPatch("{storeId:guid}/hierarchy/{nodeId:guid}/move")]
    public async Task<IActionResult> MoveNode(Guid nodeId, [FromBody] MoveNodeRequest request, CancellationToken ct)
    {
        try
        {
            await _hierarchyService.MoveNodeAsync(nodeId, request.NewParentId, ct);
            return Ok();
        }
        catch (HierarchyCycleException ex)
        {
            return BadRequest(new ProblemDetails { Title = "HierarchyCycleError", Status = 400, Detail = ex.Message });
        }
        catch (HierarchyDepthException ex)
        {
            return BadRequest(new ProblemDetails { Title = "HierarchyDepthExceeded", Status = 400, Detail = ex.Message });
        }
    }

    /// <summary>Delete a hierarchy node.</summary>
    [HttpDelete("{storeId:guid}/hierarchy/{nodeId:guid}")]
    public async Task<IActionResult> DeleteNode(Guid nodeId, [FromQuery] bool force = false, CancellationToken ct = default)
    {
        await _hierarchyService.DeleteNodeAsync(nodeId, force, ct);
        return NoContent();
    }
}
