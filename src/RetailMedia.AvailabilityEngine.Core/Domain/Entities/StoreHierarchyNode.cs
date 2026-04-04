namespace RetailMedia.AvailabilityEngine.Core.Domain.Entities;

public class StoreHierarchyNode : AuditableEntity
{
    public Guid StoreId { get; set; }
    public Guid? ParentNodeId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string MaterialisedPath { get; set; } = string.Empty;
    public int Depth { get; set; }
    public int SortOrder { get; set; }

    public Store Store { get; set; } = null!;
    public StoreHierarchyNode? ParentNode { get; set; }
    public ICollection<StoreHierarchyNode> ChildNodes { get; set; } = new List<StoreHierarchyNode>();
    public ICollection<Placement> Placements { get; set; } = new List<Placement>();
}
