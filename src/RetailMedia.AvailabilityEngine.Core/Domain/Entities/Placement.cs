using RetailMedia.AvailabilityEngine.Core.Domain.ValueObjects;

namespace RetailMedia.AvailabilityEngine.Core.Domain.Entities;

public class Placement : AuditableEntity
{
    public Guid StoreHierarchyNodeId { get; set; }
    public Guid PlacementVariantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ExternalId { get; set; } = string.Empty;
    public int MaxConcurrentBookings { get; set; } = 1;
    public bool IsArchived { get; set; }
    public string? Metadata { get; set; }
    public GridPosition? GridPosition { get; set; }

    public StoreHierarchyNode HierarchyNode { get; set; } = null!;
    public PlacementVariant Variant { get; set; } = null!;
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}
