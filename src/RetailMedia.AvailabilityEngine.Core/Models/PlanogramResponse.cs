using RetailMedia.AvailabilityEngine.Core.Domain.ValueObjects;

namespace RetailMedia.AvailabilityEngine.Core.Models;

public class PlanogramResponse
{
    public Guid StoreId { get; set; }
    public string StoreName { get; set; } = string.Empty;
    public int GridWidth { get; set; }
    public int GridHeight { get; set; }
    public DateRange QueryPeriod { get; set; } = null!;
    public List<PlacementSummary> Placements { get; set; } = new();
    public DateTimeOffset AssembledAt { get; set; } = DateTimeOffset.UtcNow;
}

public class PlacementSummary
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string PlacementTypeName { get; set; } = string.Empty;
    public string VariantName { get; set; } = string.Empty;
    public GridPosition? GridPosition { get; set; }
    public string[] CategoryPath { get; set; } = Array.Empty<string>();
    public AvailabilityStatus AvailabilityStatus { get; set; }
    public decimal BookedPct { get; set; }
    public bool IsArchived { get; set; }
}
