using RetailMedia.AvailabilityEngine.Core.Domain.ValueObjects;

namespace RetailMedia.AvailabilityEngine.Core.Models;

public class StoreInsightsResponse
{
    public Guid StoreId { get; set; }
    public DateRange Period { get; set; } = null!;
    public List<CategoryUtilisation> UtilisationByCategory { get; set; } = new();
    public List<UnderUtilisedPlacement> TopUnderUtilisedPlacements { get; set; } = new();
    public decimal BookingFillRate { get; set; }
    public DateTimeOffset DataFreshnessAt { get; set; } = DateTimeOffset.UtcNow;
}

public class NetworkInsightsResponse
{
    public Guid TenantId { get; set; }
    public DateRange Period { get; set; } = null!;
    public decimal OverallUtilisationPct { get; set; }
    public int TotalPlacements { get; set; }
    public int TotalBookings { get; set; }
    public List<StoreInsightsSummary> TopStores { get; set; } = new();
    public DateTimeOffset DataFreshnessAt { get; set; } = DateTimeOffset.UtcNow;
}

public class CategoryUtilisation
{
    public Guid CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public decimal UtilisationPct { get; set; }
    public int TotalSlots { get; set; }
    public int BookedSlots { get; set; }
}

public class UnderUtilisedPlacement
{
    public Guid PlacementId { get; set; }
    public string PlacementName { get; set; } = string.Empty;
    public int RemainingCapacity { get; set; }
    public decimal UtilisationPct { get; set; }
}

public class StoreInsightsSummary
{
    public Guid StoreId { get; set; }
    public string StoreName { get; set; } = string.Empty;
    public decimal UtilisationPct { get; set; }
}
