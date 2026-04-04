using RetailMedia.AvailabilityEngine.Core.Domain.ValueObjects;

namespace RetailMedia.AvailabilityEngine.Core.Domain.Entities;

public class BookingConflict : AuditableEntity
{
    public Guid AttemptedBookingId { get; set; }
    public Guid ConflictingBookingId { get; set; }
    public DateRange OverlapPeriod { get; set; } = null!;

    public Booking AttemptedBooking { get; set; } = null!;
    public Booking ConflictingBooking { get; set; } = null!;
}
