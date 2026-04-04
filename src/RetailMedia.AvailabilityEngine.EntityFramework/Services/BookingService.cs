using Microsoft.EntityFrameworkCore;
using RetailMedia.AvailabilityEngine.Core.Domain.Entities;
using RetailMedia.AvailabilityEngine.Core.Domain.Exceptions;
using RetailMedia.AvailabilityEngine.Core.Domain.ValueObjects;
using RetailMedia.AvailabilityEngine.Core.Interfaces.Services;

namespace RetailMedia.AvailabilityEngine.EntityFramework.Services;

public class BookingService : IBookingService
{
    private readonly AvailabilityDbContext _db;
    private readonly ITenantContext _tenantContext;

    public BookingService(AvailabilityDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Booking> CreateBookingAsync(CreateBookingRequest request, CancellationToken ct = default)
    {
        // Idempotency check
        if (!string.IsNullOrEmpty(request.IdempotencyKey))
        {
            var existing = await _db.Bookings
                .FirstOrDefaultAsync(b => b.IdempotencyKey == request.IdempotencyKey && b.TenantId == _tenantContext.TenantId, ct);
            if (existing != null) return existing;
        }

        var placement = await _db.Placements
            .FirstOrDefaultAsync(p => p.Id == request.PlacementId && p.TenantId == _tenantContext.TenantId, ct)
            ?? throw new KeyNotFoundException($"Placement {request.PlacementId} not found.");

        if (placement.IsArchived)
            throw new PlacementArchivedExceptionDomain(request.PlacementId);

        // Use serializable isolation + row-level locking to prevent double-booking
        await using var transaction = await _db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, ct);

        try
        {
            var conflicting = await _db.Bookings
                .Where(b =>
                    b.PlacementId == request.PlacementId &&
                    b.TenantId == _tenantContext.TenantId &&
                    b.Status == BookingStatus.Active &&
                    EF.Property<DateOnly>(b.DateRange, "StartDate") <= request.DateRange.EndDate &&
                    EF.Property<DateOnly>(b.DateRange, "EndDate") >= request.DateRange.StartDate)
                .ToListAsync(ct);

            if (conflicting.Count >= placement.MaxConcurrentBookings)
            {
                var overlapStart = conflicting.Max(b => b.DateRange.StartDate > request.DateRange.StartDate ? b.DateRange.StartDate : request.DateRange.StartDate);
                var overlapEnd = conflicting.Min(b => b.DateRange.EndDate < request.DateRange.EndDate ? b.DateRange.EndDate : request.DateRange.EndDate);
                throw new BookingConflictException(conflicting.Select(b => b.Id).ToArray(), overlapStart, overlapEnd);
            }

            var booking = new Booking
            {
                TenantId = _tenantContext.TenantId,
                PlacementId = request.PlacementId,
                DateRange = request.DateRange,
                CampaignId = request.CampaignId,
                AdvertiserName = request.AdvertiserName[..Math.Min(request.AdvertiserName.Length, 500)],
                IdempotencyKey = request.IdempotencyKey,
                Metadata = request.Metadata,
                Status = BookingStatus.Active
            };

            _db.Bookings.Add(booking);
            await _db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return booking;
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<Booking> GetBookingAsync(Guid bookingId, CancellationToken ct = default)
        => await _db.Bookings
               .FirstOrDefaultAsync(b => b.Id == bookingId && b.TenantId == _tenantContext.TenantId, ct)
           ?? throw new KeyNotFoundException($"Booking {bookingId} not found.");

    public async Task<(IReadOnlyList<Booking> Items, int TotalCount)> ListBookingsAsync(ListBookingsFilter filter, CancellationToken ct = default)
    {
        var query = _db.Bookings.Where(b => b.TenantId == _tenantContext.TenantId);

        if (filter.PlacementId.HasValue) query = query.Where(b => b.PlacementId == filter.PlacementId.Value);
        if (filter.Status.HasValue) query = query.Where(b => b.Status == filter.Status.Value);
        if (!string.IsNullOrEmpty(filter.CampaignId)) query = query.Where(b => b.CampaignId == filter.CampaignId);

        var count = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(b => b.CreatedAt)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync(ct);

        return (items, count);
    }

    public async Task CancelBookingAsync(Guid bookingId, CancellationToken ct = default)
    {
        var booking = await GetBookingAsync(bookingId, ct);
        booking.Status = BookingStatus.Cancelled;
        booking.DeletedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<Booking> UpdateBookingDatesAsync(Guid bookingId, DateRange newDateRange, CancellationToken ct = default)
    {
        var booking = await GetBookingAsync(bookingId, ct);
        booking.DateRange = newDateRange;
        await _db.SaveChangesAsync(ct);
        return booking;
    }
}
