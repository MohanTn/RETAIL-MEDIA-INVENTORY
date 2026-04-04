namespace RetailMedia.AvailabilityEngine.Core.Domain.Entities;

public class PlacementVariant : AuditableEntity
{
    public Guid PlacementTypeId { get; set; }
    public string MachineName { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public bool IsDeprecated { get; set; }

    public PlacementType PlacementType { get; set; } = null!;
    public ICollection<Placement> Placements { get; set; } = new List<Placement>();
}
