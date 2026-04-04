using RetailMedia.AvailabilityEngine.Core.Interfaces.Services;

namespace RetailMedia.AvailabilityEngine.EntityFramework.Services;

public class TenantContext : ITenantContext
{
    public Guid TenantId { get; private set; }
    public string[] Scopes { get; private set; } = Array.Empty<string>();

    public void Initialize(Guid tenantId, string[] scopes)
    {
        TenantId = tenantId;
        Scopes = scopes;
    }

    public bool HasScope(string scope) =>
        Scopes.Contains(scope, StringComparer.OrdinalIgnoreCase);
}
