using System.Security.Claims;
using BikeMaintenance.Data;
using BikeMaintenance.DTOs;
using BikeMaintenance.Models;
using BikeMaintenance.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BikeMaintenance.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = $"{AppRoles.Customer},{AppRoles.ServiceAdmin}")]
public class BookingsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly INotificationService _notifications;

    private static readonly Dictionary<BookingStatus, BookingStatus[]> AllowedTransitions = new()
    {
        [BookingStatus.Pending] = [BookingStatus.Approved, BookingStatus.Rejected, BookingStatus.Cancelled],
        [BookingStatus.Approved] = [BookingStatus.Assigned, BookingStatus.Cancelled],
        [BookingStatus.Assigned] = [BookingStatus.PendingReview, BookingStatus.Completed],
        [BookingStatus.PendingReview] = [BookingStatus.Completed, BookingStatus.Assigned],
        [BookingStatus.Completed] = [],
        [BookingStatus.Cancelled] = [],
        [BookingStatus.Rejected] = []
    };

    public BookingsController(AppDbContext db, INotificationService notifications)
    {
        _db = db;
        _notifications = notifications;
    }

    [HttpPost]
    public async Task<ActionResult<BookingResponse>> CreateBooking([FromBody] CreateBookingRequest request)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isAdmin = User.IsInRole(AppRoles.ServiceAdmin);

        var bike = await _db.Bikes.Include(b => b.Owner).FirstOrDefaultAsync(b => b.BikeId == request.BikeId);
        if (bike is null)
        {
            return NotFound(new { message = "Bike not found." });
        }

        if (!isAdmin && bike.OwnerId != currentUserId)
        {
            return Forbid();
        }

        var bookingDate = request.BookingDate.Date;
        var hasDuplicate = await _db.ServiceBookings.AnyAsync(b =>
            b.BikeId == bike.BikeId &&
            b.BookingDate == bookingDate &&
            b.Status != BookingStatus.Cancelled &&
            b.Status != BookingStatus.Rejected &&
            b.Status != BookingStatus.Completed);

        if (hasDuplicate)
        {
            return Conflict(new { message = $"An active booking already exists for {bike.BikeNumber} on {bookingDate:yyyy-MM-dd}." });
        }

        var booking = new ServiceBooking
        {
            BikeId = bike.BikeId,
            CustomerId = bike.OwnerId,
            BookingDate = bookingDate,
            ServiceType = request.ServiceType.Trim(),
            Notes = request.Notes?.Trim(),
            Status = BookingStatus.Pending
        };

        _db.ServiceBookings.Add(booking);
        await _db.SaveChangesAsync();

        await _notifications.NotifyRoleAsync(
            AppRoles.ServiceAdmin,
            "New Service Booking Request",
            $"{bike.Owner?.FullName ?? "Customer"} requested {booking.ServiceType} for {bike.BikeNumber} on {booking.BookingDate:yyyy-MM-dd}.",
            bike.BikeId
        );

        var created = await _db.ServiceBookings
            .Include(b => b.Bike)
            .Include(b => b.Customer)
            .FirstAsync(b => b.BookingId == booking.BookingId);

        return CreatedAtAction(nameof(GetBookings), new { id = created.BookingId }, ToResponse(created));
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<BookingResponse>>> GetBookings([FromQuery] string? status = null)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isAdmin = User.IsInRole(AppRoles.ServiceAdmin);

        var query = _db.ServiceBookings
            .Include(b => b.Bike)
            .Include(b => b.Customer)
            .AsNoTracking();

        if (!isAdmin)
        {
            query = query.Where(b => b.CustomerId == currentUserId);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<BookingStatus>(status, ignoreCase: true, out var parsedStatus))
            {
                return BadRequest(new { message = $"Invalid status filter '{status}'." });
            }
            query = query.Where(b => b.Status == parsedStatus);
        }

        var bookings = await query.OrderByDescending(b => b.CreatedAt).ToListAsync();
        return Ok(bookings.Select(ToResponse));
    }

    [HttpPut("status")]
    [Authorize(Roles = AppRoles.ServiceAdmin)]
    public Task<ActionResult<BookingResponse>> UpdateStatus([FromBody] UpdateBookingStatusRequest request)
        => UpdateStatusCore(request.BookingId, request.Status, request.Reason);

    [HttpPut("{id:int}/status")]
    [Authorize(Roles = AppRoles.ServiceAdmin)]
    public Task<ActionResult<BookingResponse>> UpdateStatusById(int id, [FromBody] UpdateBookingStatusRequest request)
        => UpdateStatusCore(id, request.Status, request.Reason);

    [HttpPut("{id:int}/cancel")]
    [Authorize(Roles = AppRoles.Customer)]
    public async Task<ActionResult<BookingResponse>> CancelBooking(int id)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var booking = await _db.ServiceBookings
            .Include(b => b.Bike)
            .Include(b => b.Customer)
            .FirstOrDefaultAsync(b => b.BookingId == id);

        if (booking is null)
        {
            return NotFound(new { message = "Booking not found." });
        }

        if (booking.CustomerId != currentUserId)
        {
            return Forbid();
        }

        if (booking.Status != BookingStatus.Pending && booking.Status != BookingStatus.Approved)
        {
            return BadRequest(new { message = $"Cannot cancel booking in '{booking.Status}' status." });
        }

        booking.Status = BookingStatus.Cancelled;
        booking.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _notifications.NotifyRoleAsync(
            AppRoles.ServiceAdmin,
            "Booking Cancelled by Customer",
            $"{booking.Customer?.FullName ?? "Customer"} cancelled booking #{booking.BookingId} for {booking.Bike?.BikeNumber}.",
            booking.BikeId
        );

        return Ok(ToResponse(booking));
    }

    private async Task<ActionResult<BookingResponse>> UpdateStatusCore(int bookingId, string status, string? reason)
    {
        var booking = await _db.ServiceBookings
            .Include(b => b.Bike)
            .Include(b => b.Customer)
            .FirstOrDefaultAsync(b => b.BookingId == bookingId);

        if (booking is null)
        {
            return NotFound(new { message = "Booking not found." });
        }

        if (!Enum.TryParse<BookingStatus>(status, ignoreCase: true, out var targetStatus))
        {
            return BadRequest(new { message = $"Invalid status '{status}'." });
        }

        if (booking.Status == targetStatus)
        {
            return Ok(ToResponse(booking));
        }

        if (!AllowedTransitions.TryGetValue(booking.Status, out var nextAllowed) || !nextAllowed.Contains(targetStatus))
        {
            return BadRequest(new
            {
                message = $"Invalid status transition from '{booking.Status}' to '{targetStatus}'."
            });
        }

        booking.Status = targetStatus;
        if (targetStatus == BookingStatus.Rejected && !string.IsNullOrWhiteSpace(reason))
        {
            booking.RejectionReason = reason.Trim();
        }
        booking.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        if (targetStatus == BookingStatus.Approved)
        {
            await _notifications.SendInAppAsync(
                booking.CustomerId,
                "Service Booking Approved",
                $"Your {booking.ServiceType} request for {booking.Bike?.BikeNumber} ({booking.BookingDate:yyyy-MM-dd}) has been approved by Admin.",
                booking.BikeId
            );
        }
        else if (targetStatus == BookingStatus.Rejected)
        {
            await _notifications.SendInAppAsync(
                booking.CustomerId,
                "Service Booking Rejected",
                $"Your {booking.ServiceType} request for {booking.Bike?.BikeNumber} was rejected.{(string.IsNullOrWhiteSpace(booking.RejectionReason) ? "" : $" Reason: {booking.RejectionReason}")}",
                booking.BikeId
            );
        }

        return Ok(ToResponse(booking));
    }

    public static BookingResponse ToResponse(ServiceBooking booking) =>
        new(
            booking.BookingId,
            booking.BikeId,
            booking.Bike?.BikeNumber ?? string.Empty,
            booking.Bike is null ? string.Empty : $"{booking.Bike.Brand} {booking.Bike.Model}",
            booking.CustomerId,
            booking.Customer?.FullName ?? string.Empty,
            booking.BookingDate,
            booking.ServiceType,
            booking.Notes,
            booking.RejectionReason,
            booking.Status.ToString(),
            booking.CreatedAt,
            booking.UpdatedAt
        );
}
