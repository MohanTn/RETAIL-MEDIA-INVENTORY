namespace RetailMedia.AvailabilityEngine.Core.Domain.Entities;

public class Store : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string ExternalId { get; set; } = string.Empty;
    public int GridWidth { get; set; }
    public int GridHeight { get; set; }
    public string? Metadata { get; set; }

    public ICollection<StoreHierarchyNode> HierarchyNodes { get; set; } = new List<StoreHierarchyNode>();
}
