using Microsoft.AspNetCore.Mvc;
using RetailMedia.AvailabilityEngine.Api.Filters;
using RetailMedia.AvailabilityEngine.Core.Domain.Exceptions;
using RetailMedia.AvailabilityEngine.Core.Domain.ValueObjects;
using RetailMedia.AvailabilityEngine.Core.Interfaces.Services;
using ApiDtos = RetailMedia.AvailabilityEngine.Api.DTOs;

namespace RetailMedia.AvailabilityEngine.Api.Controllers;

[ApiController]
[Route("api/v1/bookings")]
[RequireScope("write:bookings")]
public class BookingsController : ControllerBase
{
    private readonly IBookingService _bookingService;

    public BookingsController(IBookingService bookingService) => _bookingService = bookingService;

    /// <summary>Create a booking.</summary>
    [HttpPost]
    [ProducesResponseType(201)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    public async Task<IActionResult> CreateBooking([FromBody] ApiDtos.CreateBookingRequest request, CancellationToken ct)
    {
        try
        {
            var booking = await _bookingService.CreateBookingAsync(new Core.Interfaces.Services.CreateBookingRequest
            {
                PlacementId = request.PlacementId,
                DateRange = new DateRange(request.StartDate, request.EndDate),
                CampaignId = request.CampaignId,
                AdvertiserName = request.AdvertiserName,
                IdempotencyKey = request.IdempotencyKey,
                Metadata = request.Metadata
            }, ct);
            return CreatedAtAction(nameof(GetBooking), new { bookingId = booking.Id }, booking);
        }
        catch (BookingConflictException ex)
        {
            return Conflict(new
            {
                type = "https://httpstatuses.com/409",
                title = "BookingConflict",
                status = 409,
                detail = ex.Message,
                conflictingBookingIds = ex.ConflictingBookingIds,
                overlapPeriod = new { start = ex.OverlapPeriod.Start, end = ex.OverlapPeriod.End }
            });
        }
        catch (PlacementArchivedExceptionDomain ex)
        {
            return BadRequest(new ProblemDetails { Title = "PlacementArchived", Status = 400, Detail = ex.Message });
        }
    }

    /// <summary>Get a booking by ID.</summary>
    [HttpGet("{bookingId:guid}")]
    [RequireScope("read:availability")]
    public async Task<IActionResult> GetBooking(Guid bookingId, CancellationToken ct)
    {
        try
        {
            var booking = await _bookingService.GetBookingAsync(bookingId, ct);
            return Ok(booking);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    /// <summary>List bookings with filters.</summary>
    [HttpGet]
    [RequireScope("read:availability")]
    public async Task<IActionResult> ListBookings(
        [FromQuery] Guid? placementId,
        [FromQuery] string? campaignId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default)
    {
        var (items, total) = await _bookingService.ListBookingsAsync(new ListBookingsFilter
        {
            PlacementId = placementId,
            CampaignId = campaignId,
            Page = page,
            PageSize = pageSize
        }, ct);
        return Ok(new ApiDtos.PagedResponse<object>(items.Cast<object>().ToList(), total, page, pageSize));
    }

    /// <summary>Cancel a booking.</summary>
    [HttpDelete("{bookingId:guid}")]
    public async Task<IActionResult> CancelBooking(Guid bookingId, CancellationToken ct)
    {
        try
        {
            await _bookingService.CancelBookingAsync(bookingId, ct);
            return NoContent();
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    /// <summary>Update booking date range.</summary>
    [HttpPatch("{bookingId:guid}/dates")]
    public async Task<IActionResult> UpdateBookingDates(Guid bookingId, [FromBody] ApiDtos.UpdateBookingDatesRequest request, CancellationToken ct)
    {
        var booking = await _bookingService.UpdateBookingDatesAsync(bookingId, new DateRange(request.StartDate, request.EndDate), ct);
        return Ok(booking);
    }
}
