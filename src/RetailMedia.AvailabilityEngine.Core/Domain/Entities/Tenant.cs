namespace RetailMedia.AvailabilityEngine.Core.Domain.Entities;

public class Tenant : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public ICollection<ApiKey> ApiKeys { get; set; } = new List<ApiKey>();
    public ICollection<Store> Stores { get; set; } = new List<Store>();
    public ICollection<PlacementType> PlacementTypes { get; set; } = new List<PlacementType>();
}
