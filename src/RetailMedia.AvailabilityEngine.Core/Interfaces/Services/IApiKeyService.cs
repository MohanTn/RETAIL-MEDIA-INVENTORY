using RetailMedia.AvailabilityEngine.Core.Domain.Entities;

namespace RetailMedia.AvailabilityEngine.Core.Interfaces.Services;

public class ApiKeyValidationResult
{
    public bool IsValid { get; set; }
    public Guid TenantId { get; set; }
    public string[] Scopes { get; set; } = Array.Empty<string>();
}

public interface IApiKeyService
{
    Task<Tenant> CreateTenantAsync(string name, string slug, CancellationToken ct = default);
    Task<(ApiKey Key, string PlainTextKey)> IssueApiKeyAsync(Guid tenantId, string name, string[] scopes, DateTimeOffset? expiresAt = null, CancellationToken ct = default);
    Task<ApiKeyValidationResult> ValidateApiKeyAsync(string plainTextKey, CancellationToken ct = default);
    Task RevokeApiKeyAsync(Guid keyId, CancellationToken ct = default);
    Task<IReadOnlyList<ApiKey>> ListApiKeysAsync(Guid tenantId, CancellationToken ct = default);
}
