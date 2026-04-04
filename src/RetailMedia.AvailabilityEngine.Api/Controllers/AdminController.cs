using Microsoft.AspNetCore.Mvc;
using RetailMedia.AvailabilityEngine.Api.DTOs;
using RetailMedia.AvailabilityEngine.Api.Filters;
using RetailMedia.AvailabilityEngine.Core.Interfaces.Services;

namespace RetailMedia.AvailabilityEngine.Api.Controllers;

[ApiController]
[Route("api/v1/admin")]
public class AdminController : ControllerBase
{
    private readonly IApiKeyService _apiKeyService;
    private readonly IConfiguration _configuration;

    public AdminController(IApiKeyService apiKeyService, IConfiguration configuration)
    {
        _apiKeyService = apiKeyService;
        _configuration = configuration;
    }

    /// <summary>Creates a new tenant. Requires super-admin key.</summary>
    [HttpPost("tenants")]
    [ProducesResponseType(typeof(object), 201)]
    [ProducesResponseType(typeof(ProblemDetails), 401)]
    public async Task<IActionResult> CreateTenant([FromBody] CreateTenantRequest request, CancellationToken ct)
    {
        if (!ValidateSuperAdminKey())
            return Unauthorized(new ProblemDetails { Title = "Unauthorized", Status = 401, Detail = "Super-admin key required." });

        var tenant = await _apiKeyService.CreateTenantAsync(request.Name, request.Slug, ct);
        return CreatedAtAction(null, new { id = tenant.Id, name = tenant.Name, slug = tenant.Slug, createdAt = tenant.CreatedAt });
    }

    /// <summary>Issues a new API key for a tenant.</summary>
    [HttpPost("tenants/{tenantId:guid}/api-keys")]
    [ProducesResponseType(typeof(ApiKeyCreatedResponse), 201)]
    [ProducesResponseType(typeof(ProblemDetails), 401)]
    public async Task<IActionResult> IssueApiKey(Guid tenantId, [FromBody] CreateApiKeyRequest request, CancellationToken ct)
    {
        if (!ValidateSuperAdminKey())
            return Unauthorized(new ProblemDetails { Title = "Unauthorized", Status = 401, Detail = "Super-admin key required." });

        var (key, plainText) = await _apiKeyService.IssueApiKeyAsync(tenantId, request.Name, request.Scopes, request.ExpiresAt, ct);
        return Created($"api/v1/admin/tenants/{tenantId}/api-keys/{key.Id}",
            new ApiKeyCreatedResponse(key.Id, plainText, key.Scopes, key.ExpiresAt));
    }

    /// <summary>Lists API keys for a tenant (does not return plain-text key).</summary>
    [HttpGet("tenants/{tenantId:guid}/api-keys")]
    [RequireScope("admin:keys")]
    public async Task<IActionResult> ListApiKeys(Guid tenantId, CancellationToken ct)
    {
        var keys = await _apiKeyService.ListApiKeysAsync(tenantId, ct);
        return Ok(keys.Select(k => new { k.Id, k.Name, k.KeyPrefix, k.Scopes, k.ExpiresAt, k.IsActive, k.LastUsedAt }));
    }

    /// <summary>Revokes an API key.</summary>
    [HttpDelete("tenants/{tenantId:guid}/api-keys/{keyId:guid}")]
    [RequireScope("admin:keys")]
    public async Task<IActionResult> RevokeApiKey(Guid keyId, CancellationToken ct)
    {
        await _apiKeyService.RevokeApiKeyAsync(keyId, ct);
        return NoContent();
    }

    private bool ValidateSuperAdminKey()
    {
        var superAdminKey = _configuration["SUPER_ADMIN_KEY"];
        if (string.IsNullOrEmpty(superAdminKey)) return false;
        if (!Request.Headers.TryGetValue("X-Api-Key", out var provided)) return false;
        return string.Equals(provided.ToString(), superAdminKey, StringComparison.Ordinal);
    }
}
