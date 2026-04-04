using RetailMedia.AvailabilityEngine.Core.Domain.ValueObjects;

namespace RetailMedia.AvailabilityEngine.Core.Domain.Entities;

public enum BookingStatus { Active, Cancelled }

public class Booking : AuditableEntity
{
    public Guid PlacementId { get; set; }
    public string CampaignId { get; set; } = string.Empty;
    public string AdvertiserName { get; set; } = string.Empty;
    public DateRange DateRange { get; set; } = null!;
    public BookingStatus Status { get; set; } = BookingStatus.Active;
    public string? IdempotencyKey { get; set; }
    public string? Metadata { get; set; }

    public Placement Placement { get; set; } = null!;
    public ICollection<BookingConflict> Conflicts { get; set; } = new List<BookingConflict>();
}
