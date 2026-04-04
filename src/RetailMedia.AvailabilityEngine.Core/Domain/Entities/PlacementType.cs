namespace RetailMedia.AvailabilityEngine.Core.Domain.Entities;

public class PlacementType : AuditableEntity
{
    public string MachineName { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public bool IsSystemDefined { get; set; }

    public ICollection<PlacementVariant> Variants { get; set; } = new List<PlacementVariant>();
}
