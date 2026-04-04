namespace RetailMedia.AvailabilityEngine.Core.Models;

public enum AvailabilityStatus { Available, PartiallyBooked, FullyBooked }

public class AvailabilityResult
{
    public Guid PlacementId { get; set; }
    public AvailabilityStatus Status { get; set; }
    public int MaxConcurrentBookings { get; set; }
    public int BookedCount { get; set; }
    public int RemainingCapacity => MaxConcurrentBookings - BookedCount;
    public DateTimeOffset QueriedAt { get; set; } = DateTimeOffset.UtcNow;
}
