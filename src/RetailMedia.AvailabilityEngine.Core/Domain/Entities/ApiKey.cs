namespace RetailMedia.AvailabilityEngine.Core.Domain.Entities;

public class ApiKey : AuditableEntity
{
    public string KeyHash { get; set; } = string.Empty;
    public string KeySalt { get; set; } = string.Empty;
    public string KeyPrefix { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string[] Scopes { get; set; } = Array.Empty<string>();
    public bool IsActive { get; set; } = true;
    public DateTimeOffset? ExpiresAt { get; set; }
    public DateTimeOffset? LastUsedAt { get; set; }

    public Tenant Tenant { get; set; } = null!;
}
