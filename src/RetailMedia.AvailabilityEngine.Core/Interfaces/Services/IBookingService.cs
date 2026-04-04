using RetailMedia.AvailabilityEngine.Core.Domain.Entities;
using RetailMedia.AvailabilityEngine.Core.Domain.ValueObjects;

namespace RetailMedia.AvailabilityEngine.Core.Interfaces.Services;

public class CreateBookingRequest
{
    public Guid PlacementId { get; set; }
    public DateRange DateRange { get; set; } = null!;
    public string CampaignId { get; set; } = string.Empty;
    public string AdvertiserName { get; set; } = string.Empty;
    public string? IdempotencyKey { get; set; }
    public string? Metadata { get; set; }
}

public class ListBookingsFilter
{
    public Guid? PlacementId { get; set; }
    public DateRange? DateRange { get; set; }
    public BookingStatus? Status { get; set; }
    public string? CampaignId { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public interface IBookingService
{
    Task<Booking> CreateBookingAsync(CreateBookingRequest request, CancellationToken ct = default);
    Task<Booking> GetBookingAsync(Guid bookingId, CancellationToken ct = default);
    Task<(IReadOnlyList<Booking> Items, int TotalCount)> ListBookingsAsync(ListBookingsFilter filter, CancellationToken ct = default);
    Task CancelBookingAsync(Guid bookingId, CancellationToken ct = default);
    Task<Booking> UpdateBookingDatesAsync(Guid bookingId, DateRange newDateRange, CancellationToken ct = default);
}
