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
[Route("api/service-records")]
[Authorize]
public class ServiceRecordsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IExpenseService _expenseService;
    private readonly INotificationService _notifications;

    public ServiceRecordsController(
        AppDbContext db,
        IExpenseService expenseService,
        INotificationService notifications)
    {
        _db = db;
        _expenseService = expenseService;
        _notifications = notifications;
    }

    [HttpPost]
    [Authorize(Roles = $"{AppRoles.Mechanic},{AppRoles.ServiceAdmin}")]
    public async Task<ActionResult<ServiceRecordResponse>> Create([FromBody] CreateServiceRecordRequest request)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isAdmin = User.IsInRole(AppRoles.ServiceAdmin);

        var bike = await _db.Bikes.FindAsync(request.BikeId);
        if (bike is null)
        {
            return NotFound(new { message = "Bike not found." });
        }

        string mechanicId = currentUserId;
        ServiceBooking? booking = null;
        if (request.BookingId.HasValue)
        {
            booking = await _db.ServiceBookings.FirstOrDefaultAsync(b => b.BookingId == request.BookingId.Value);
            if (booking is null)
            {
                return NotFound(new { message = "Service booking not found." });
            }

            if (booking.BikeId != request.BikeId)
            {
                return BadRequest(new { message = "Booking does not belong to the specified bike." });
            }

            var assignment = await _db.MechanicAssignments.FirstOrDefaultAsync(a => a.BookingId == booking.BookingId);
            if (!isAdmin && (assignment is null || assignment.MechanicId != currentUserId))
            {
                return Forbid();
            }

            if (assignment is not null)
            {
                mechanicId = assignment.MechanicId;
            }

            booking.Status = isAdmin ? BookingStatus.Completed : BookingStatus.PendingReview;
            booking.UpdatedAt = DateTime.UtcNow;
        }

        var record = new ServiceRecord
        {
            BookingId = request.BookingId,
            BikeId = request.BikeId,
            MechanicId = mechanicId,
            ServiceDate = request.ServiceDate.Date,
            NextServiceDate = request.NextServiceDate?.Date ?? request.ServiceDate.Date.AddMonths(3),
            OdometerKm = request.OdometerKm,
            LaborCost = request.LaborCost,
            Notes = request.Notes?.Trim(),
            IsReviewedByAdmin = isAdmin,
            ReviewedByAdminId = isAdmin ? currentUserId : null,
            ReviewedAt = isAdmin ? DateTime.UtcNow : null,
            Tasks = request.Tasks.Select(t => new ServiceTask
            {
                TaskType = Enum.Parse<ServiceTaskType>(t.TaskType, ignoreCase: true),
                Description = t.Description?.Trim(),
                Cost = t.Cost,
                IsCompleted = t.IsCompleted
            }).ToList()
        };

        _db.ServiceRecords.Add(record);
        await _db.SaveChangesAsync();
        await _expenseService.SyncForServiceRecordAsync(record.ServiceRecordId);

        var created = await LoadRecordQuery().FirstAsync(sr => sr.ServiceRecordId == record.ServiceRecordId);

        if (!isAdmin)
        {
            await _notifications.NotifyRoleAsync(
                AppRoles.ServiceAdmin,
                "Service Completed — Pending Review",
                $"Mechanic {created.Mechanic?.FullName} submitted service record #{created.ServiceRecordId} for {bike.BikeNumber}. Review and share with customer.",
                bike.BikeId
            );
        }

        return CreatedAtAction(nameof(GetById), new { id = created.ServiceRecordId }, ToResponse(created));
    }

    [HttpPost("{id:int}/review")]
    [Authorize(Roles = AppRoles.ServiceAdmin)]
    public async Task<ActionResult<ServiceRecordResponse>> ReviewAndShare(int id, [FromBody] ReviewServiceRecordRequest? request)
    {
        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var record = await LoadRecordQuery().FirstOrDefaultAsync(sr => sr.ServiceRecordId == id);
        if (record is null)
        {
            return NotFound(new { message = "Service record not found." });
        }

        record.IsReviewedByAdmin = true;
        record.ReviewedByAdminId = adminId;
        record.ReviewedAt = DateTime.UtcNow;
        record.AdminReviewNotes = request?.AdminReviewNotes?.Trim();

        if (record.BookingId.HasValue)
        {
            var booking = await _db.ServiceBookings.FirstOrDefaultAsync(b => b.BookingId == record.BookingId.Value);
            if (booking is not null)
            {
                booking.Status = BookingStatus.Completed;
                booking.UpdatedAt = DateTime.UtcNow;
            }
        }

        await _db.SaveChangesAsync();
        await _expenseService.SyncForServiceRecordAsync(record.ServiceRecordId);

        if (record.Bike is not null)
        {
            var totalCost = record.LaborCost + record.Tasks.Sum(t => t.Cost);
            await _notifications.SendInAppAsync(
                record.Bike.OwnerId,
                "Service Summary & Expense Ready",
                $"Your service for {record.Bike.BikeNumber} has been reviewed by Admin. Service Cost: {totalCost:0.00}. Check Service History & Expenses for details.",
                record.BikeId
            );
        }

        return Ok(ToResponse(record));
    }

    [HttpPost("{id:int}/request-revision")]
    [Authorize(Roles = AppRoles.ServiceAdmin)]
    public async Task<ActionResult<ServiceRecordResponse>> RequestRevision(int id, [FromBody] ReviewServiceRecordRequest? request)
    {
        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var record = await LoadRecordQuery().FirstOrDefaultAsync(sr => sr.ServiceRecordId == id);
        if (record is null)
        {
            return NotFound(new { message = "Service record not found." });
        }

        record.IsReviewedByAdmin = false;
        record.ReviewedByAdminId = adminId;
        record.ReviewedAt = DateTime.UtcNow;
        record.AdminReviewNotes = string.IsNullOrWhiteSpace(request?.AdminReviewNotes)
            ? "Revision requested by Admin."
            : request.AdminReviewNotes.Trim();

        if (record.BookingId.HasValue)
        {
            var booking = await _db.ServiceBookings.FirstOrDefaultAsync(b => b.BookingId == record.BookingId.Value);
            if (booking is not null)
            {
                booking.Status = BookingStatus.Assigned;
                booking.UpdatedAt = DateTime.UtcNow;
            }
        }

        await _db.SaveChangesAsync();

        await _notifications.SendInAppAsync(
            record.MechanicId,
            "Service Revision Requested",
            $"Admin requested revision on service record #{record.ServiceRecordId} ({record.Bike?.BikeNumber}): {record.AdminReviewNotes}",
            record.BikeId
        );

        return Ok(ToResponse(record));
    }

    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Customer},{AppRoles.Mechanic},{AppRoles.ServiceAdmin}")]
    public async Task<ActionResult<IEnumerable<ServiceRecordResponse>>> GetAll([FromQuery] int? bikeId = null, [FromQuery] bool? pendingReview = null)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isAdmin = User.IsInRole(AppRoles.ServiceAdmin);
        var isMechanic = User.IsInRole(AppRoles.Mechanic);

        var query = LoadRecordQuery().AsNoTracking();

        if (!isAdmin)
        {
            if (isMechanic)
            {
                query = query.Where(sr => sr.MechanicId == currentUserId);
            }
            else
            {
                query = query.Where(sr => sr.Bike != null && sr.Bike.OwnerId == currentUserId && sr.IsReviewedByAdmin);
            }
        }
        else if (pendingReview.HasValue)
        {
            query = query.Where(sr => sr.IsReviewedByAdmin == !pendingReview.Value);
        }

        if (bikeId.HasValue)
        {
            query = query.Where(sr => sr.BikeId == bikeId.Value);
        }

        var records = await query.OrderByDescending(sr => sr.ServiceDate).ToListAsync();
        return Ok(records.Select(ToResponse));
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = $"{AppRoles.Customer},{AppRoles.Mechanic},{AppRoles.ServiceAdmin}")]
    public async Task<ActionResult<ServiceRecordResponse>> GetById(int id)
    {
        var record = await LoadRecordQuery().AsNoTracking().FirstOrDefaultAsync(sr => sr.ServiceRecordId == id);
        if (record is null)
        {
            return NotFound(new { message = "Service record not found." });
        }

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isAdmin = User.IsInRole(AppRoles.ServiceAdmin);
        var isMechanic = User.IsInRole(AppRoles.Mechanic);

        if (!isAdmin)
        {
            if (isMechanic && record.MechanicId != currentUserId)
            {
                return Forbid();
            }
            if (!isMechanic && (record.Bike?.OwnerId != currentUserId || !record.IsReviewedByAdmin))
            {
                return Forbid();
            }
        }

        return Ok(ToResponse(record));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = $"{AppRoles.Mechanic},{AppRoles.ServiceAdmin}")]
    public async Task<ActionResult<ServiceRecordResponse>> Update(int id, [FromBody] UpdateServiceRecordRequest request)
    {
        var record = await LoadRecordQuery().FirstOrDefaultAsync(sr => sr.ServiceRecordId == id);
        if (record is null)
        {
            return NotFound(new { message = "Service record not found." });
        }

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        if (!User.IsInRole(AppRoles.ServiceAdmin) && record.MechanicId != currentUserId)
        {
            return Forbid();
        }

        record.ServiceDate = request.ServiceDate.Date;
        record.NextServiceDate = request.NextServiceDate?.Date;
        record.OdometerKm = request.OdometerKm;
        record.LaborCost = request.LaborCost;
        record.Notes = request.Notes?.Trim();

        _db.ServiceTasks.RemoveRange(record.Tasks);
        record.Tasks = request.Tasks.Select(t => new ServiceTask
        {
            TaskType = Enum.Parse<ServiceTaskType>(t.TaskType, ignoreCase: true),
            Description = t.Description?.Trim(),
            Cost = t.Cost,
            IsCompleted = t.IsCompleted
        }).ToList();

        await _db.SaveChangesAsync();
        await _expenseService.SyncForServiceRecordAsync(record.ServiceRecordId);
        return Ok(ToResponse(record));
    }

    private IQueryable<ServiceRecord> LoadRecordQuery() =>
        _db.ServiceRecords
            .Include(sr => sr.Bike)
            .Include(sr => sr.Mechanic)
            .Include(sr => sr.Tasks);

    public static ServiceRecordResponse ToResponse(ServiceRecord sr)
    {
        var tasksCost = sr.Tasks.Sum(t => t.Cost);
        return new ServiceRecordResponse(
            sr.ServiceRecordId,
            sr.BookingId,
            sr.BikeId,
            sr.Bike?.BikeNumber ?? string.Empty,
            sr.Bike is null ? string.Empty : $"{sr.Bike.Brand} {sr.Bike.Model}",
            sr.MechanicId,
            sr.Mechanic?.FullName ?? string.Empty,
            sr.ServiceDate,
            sr.NextServiceDate,
            sr.OdometerKm,
            sr.LaborCost,
            tasksCost,
            sr.LaborCost + tasksCost,
            sr.Notes,
            sr.IsReviewedByAdmin,
            sr.ReviewedByAdminId,
            sr.ReviewedAt,
            sr.AdminReviewNotes,
            sr.CreatedAt,
            sr.Tasks.Select(t => new ServiceTaskResponse(
                t.ServiceTaskId,
                t.TaskType.ToString(),
                t.Description,
                t.Cost,
                t.IsCompleted
            )).ToList()
        );
    }
}
