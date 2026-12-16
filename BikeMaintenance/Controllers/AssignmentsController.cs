using System.Security.Claims;
using BikeMaintenance.Data;
using BikeMaintenance.DTOs;
using BikeMaintenance.Models;
using BikeMaintenance.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BikeMaintenance.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = $"{AppRoles.Mechanic},{AppRoles.ServiceAdmin}")]
public class AssignmentsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly INotificationService _notifications;

    public AssignmentsController(
        AppDbContext db,
        UserManager<ApplicationUser> userManager,
        INotificationService notifications)
    {
        _db = db;
        _userManager = userManager;
        _notifications = notifications;
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.ServiceAdmin)]
    public async Task<ActionResult<AssignmentResponse>> AssignMechanic([FromBody] AssignMechanicRequest request)
    {
        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        var booking = await _db.ServiceBookings
            .Include(b => b.Bike)
            .Include(b => b.Customer)
            .FirstOrDefaultAsync(b => b.BookingId == request.BookingId);

        if (booking is null)
        {
            return NotFound(new { message = "Booking not found." });
        }

        if (booking.Status != BookingStatus.Approved)
        {
            return BadRequest(new { message = $"Only 'Approved' bookings can be assigned. Current status: '{booking.Status}'." });
        }

        var existing = await _db.MechanicAssignments.AnyAsync(a => a.BookingId == request.BookingId);
        if (existing)
        {
            return Conflict(new { message = "This booking already has a mechanic assignment." });
        }

        var mechanic = await _userManager.FindByIdAsync(request.MechanicId);
        if (mechanic is null || !await _userManager.IsInRoleAsync(mechanic, AppRoles.Mechanic))
        {
            return BadRequest(new { message = "Target user does not exist or does not have the Mechanic role." });
        }

        var assignment = new MechanicAssignment
        {
            BookingId = booking.BookingId,
            MechanicId = mechanic.Id,
            AssignedByAdminId = adminId,
            Notes = request.Notes?.Trim()
        };

        booking.Status = BookingStatus.Assigned;
        booking.UpdatedAt = DateTime.UtcNow;

        _db.MechanicAssignments.Add(assignment);
        await _db.SaveChangesAsync();

        await _notifications.SendInAppAsync(
            mechanic.Id,
            "New Job Assigned",
            $"You have been assigned {booking.ServiceType} for {booking.Bike?.BikeNumber} on {booking.BookingDate:yyyy-MM-dd}.",
            booking.BikeId
        );

        await _notifications.SendInAppAsync(
            booking.CustomerId,
            "Mechanic Assigned",
            $"Mechanic {mechanic.FullName} has been assigned to your {booking.ServiceType} booking for {booking.Bike?.BikeNumber}.",
            booking.BikeId
        );

        assignment.Booking = booking;
        assignment.Mechanic = mechanic;

        return CreatedAtAction(nameof(GetAssignments), new { id = assignment.AssignmentId }, ToResponse(assignment));
    }

    [HttpPut("{bookingId:int}")]
    [Authorize(Roles = AppRoles.ServiceAdmin)]
    public async Task<ActionResult<AssignmentResponse>> ReassignMechanic(int bookingId, [FromBody] ReassignMechanicRequest request)
    {
        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        var assignment = await _db.MechanicAssignments
            .Include(a => a.Booking).ThenInclude(b => b!.Bike)
            .Include(a => a.Booking).ThenInclude(b => b!.Customer)
            .FirstOrDefaultAsync(a => a.BookingId == bookingId);

        if (assignment is null || assignment.Booking is null)
        {
            return NotFound(new { message = "Assignment not found for this booking." });
        }

        if (assignment.Booking.Status != BookingStatus.Assigned)
        {
            return BadRequest(new { message = $"Only 'Assigned' bookings can be reassigned. Current status: '{assignment.Booking.Status}'." });
        }

        var mechanic = await _userManager.FindByIdAsync(request.MechanicId);
        if (mechanic is null || !await _userManager.IsInRoleAsync(mechanic, AppRoles.Mechanic))
        {
            return BadRequest(new { message = "Target user does not exist or does not have the Mechanic role." });
        }

        assignment.MechanicId = mechanic.Id;
        assignment.AssignedByAdminId = adminId;
        assignment.AssignedAt = DateTime.UtcNow;
        if (!string.IsNullOrWhiteSpace(request.Notes))
        {
            assignment.Notes = request.Notes.Trim();
        }

        await _db.SaveChangesAsync();

        await _notifications.SendInAppAsync(
            mechanic.Id,
            "Job Reassigned to You",
            $"You have been assigned {assignment.Booking.ServiceType} for {assignment.Booking.Bike?.BikeNumber} on {assignment.Booking.BookingDate:yyyy-MM-dd}.",
            assignment.Booking.BikeId
        );

        await _notifications.SendInAppAsync(
            assignment.Booking.CustomerId,
            "Mechanic Updated",
            $"Mechanic {mechanic.FullName} is now assigned to your {assignment.Booking.ServiceType} booking for {assignment.Booking.Bike?.BikeNumber}.",
            assignment.Booking.BikeId
        );

        assignment.Mechanic = mechanic;
        return Ok(ToResponse(assignment));
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<AssignmentResponse>>> GetAssignments(
        [FromQuery] string? mechanicId = null,
        [FromQuery] string? status = null)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isAdmin = User.IsInRole(AppRoles.ServiceAdmin);

        var query = _db.MechanicAssignments
            .Include(a => a.Booking).ThenInclude(b => b!.Bike)
            .Include(a => a.Booking).ThenInclude(b => b!.Customer)
            .Include(a => a.Mechanic)
            .AsNoTracking();

        if (!isAdmin)
        {
            query = query.Where(a => a.MechanicId == currentUserId);
        }
        else if (!string.IsNullOrWhiteSpace(mechanicId))
        {
            query = query.Where(a => a.MechanicId == mechanicId);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<BookingStatus>(status, ignoreCase: true, out var parsedStatus))
            {
                return BadRequest(new { message = $"Invalid status filter '{status}'." });
            }
            query = query.Where(a => a.Booking != null && a.Booking.Status == parsedStatus);
        }

        var assignments = await query.OrderByDescending(a => a.AssignedAt).ToListAsync();
        return Ok(assignments.Select(ToResponse));
    }

    [HttpGet("my-jobs")]
    [Authorize(Roles = AppRoles.Mechanic)]
    public Task<ActionResult<IEnumerable<AssignmentResponse>>> GetMyJobs([FromQuery] string? status = null)
        => GetAssignments(null, status);

    private static AssignmentResponse ToResponse(MechanicAssignment a) =>
        new(
            a.AssignmentId,
            a.BookingId,
            a.Booking?.Status.ToString() ?? string.Empty,
            a.Booking?.BookingDate ?? default,
            a.Booking?.ServiceType ?? string.Empty,
            a.Booking?.BikeId ?? 0,
            a.Booking?.Bike?.BikeNumber ?? string.Empty,
            a.Booking?.Bike is null ? string.Empty : $"{a.Booking.Bike.Brand} {a.Booking.Bike.Model}",
            a.Booking?.Customer?.FullName ?? string.Empty,
            a.MechanicId,
            a.Mechanic?.FullName ?? string.Empty,
            a.AssignedByAdminId,
            a.Notes,
            a.AssignedAt
        );
}
