namespace RetailMedia.AvailabilityEngine.Core.Interfaces.Services;

public interface ITenantContext
{
    Guid TenantId { get; }
    string[] Scopes { get; }
    bool HasScope(string scope);
}
