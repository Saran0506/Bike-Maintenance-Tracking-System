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
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IExpenseService _expenseService;

    public DashboardController(
        AppDbContext db,
        UserManager<ApplicationUser> userManager,
        IExpenseService expenseService)
    {
        _db = db;
        _userManager = userManager;
        _expenseService = expenseService;
    }

    [HttpGet("customer")]
    [Authorize(Roles = AppRoles.Customer)]
    public async Task<ActionResult<CustomerDashboardResponse>> GetCustomerDashboard()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        await _expenseService.SyncMissingAsync();

        var bikes = await _db.Bikes.AsNoTracking().Where(b => b.OwnerId == userId && b.IsActive).ToListAsync();
        var today = DateTime.UtcNow.Date;
        var alerts = new List<ExpiringDocumentAlert>();

        foreach (var bike in bikes)
        {
            AddExpiryAlertIfNeeded(alerts, bike, "Insurance", bike.InsuranceExpiryDate, today);
            AddExpiryAlertIfNeeded(alerts, bike, "RC", bike.RcExpiryDate, today);
        }

        var upcomingBookings = await _db.ServiceBookings
            .Include(b => b.Bike)
            .Include(b => b.Customer)
            .AsNoTracking()
            .Where(b => b.CustomerId == userId
                     && b.Status != BookingStatus.Completed
                     && b.Status != BookingStatus.Cancelled
                     && b.Status != BookingStatus.Rejected)
            .OrderBy(b => b.BookingDate)
            .ToListAsync();

        var recentExpenses = await _db.Expenses
            .Include(e => e.Bike)
            .Include(e => e.ServiceRecord)
            .AsNoTracking()
            .Where(e => e.OwnerId == userId && e.ServiceRecord != null && e.ServiceRecord.IsReviewedByAdmin)
            .OrderByDescending(e => e.ExpenseDate)
            .Take(5)
            .ToListAsync();

        return Ok(new CustomerDashboardResponse(
            bikes.Count,
            upcomingBookings.Count,
            alerts.Count,
            alerts.OrderBy(a => a.DaysRemaining).ToList(),
            upcomingBookings.Select(BookingsController.ToResponse).ToList(),
            recentExpenses.Select(e => new ExpenseResponse(
                e.ExpenseId,
                e.ServiceRecordId,
                e.BikeId,
                e.Bike?.BikeNumber ?? string.Empty,
                e.Bike is null ? string.Empty : $"{e.Bike.Brand} {e.Bike.Model}",
                e.OwnerId,
                e.ServiceCost,
                e.PartsCost,
                e.TotalCost,
                e.ExpenseDate
            )).ToList()
        ));
    }

    [HttpGet("mechanic")]
    [Authorize(Roles = AppRoles.Mechanic)]
    public async Task<ActionResult<MechanicDashboardResponse>> GetMechanicDashboard()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        var assigned = await _db.MechanicAssignments
            .Include(a => a.Booking).ThenInclude(b => b!.Bike)
            .Include(a => a.Booking).ThenInclude(b => b!.Customer)
            .Include(a => a.Mechanic)
            .AsNoTracking()
            .Where(a => a.MechanicId == userId && a.Booking != null && a.Booking.Status == BookingStatus.Assigned)
            .OrderByDescending(a => a.AssignedAt)
            .ToListAsync();

        var completed = await _db.ServiceRecords
            .Include(sr => sr.Bike)
            .Include(sr => sr.Mechanic)
            .Include(sr => sr.Tasks)
            .AsNoTracking()
            .Where(sr => sr.MechanicId == userId)
            .OrderByDescending(sr => sr.ServiceDate)
            .ToListAsync();

        return Ok(new MechanicDashboardResponse(
            assigned.Count,
            completed.Count,
            assigned.Select(a => new AssignmentResponse(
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
            )).ToList(),
            completed.Select(ServiceRecordsController.ToResponse).ToList()
        ));
    }

    [HttpGet("admin")]
    [Authorize(Roles = AppRoles.ServiceAdmin)]
    public async Task<ActionResult<AdminDashboardResponse>> GetAdminDashboard()
    {
        var customers = await _userManager.GetUsersInRoleAsync(AppRoles.Customer);
        var totalServices = await _db.ServiceRecords.CountAsync();

        var pending = await _db.ServiceBookings
            .Include(b => b.Bike)
            .Include(b => b.Customer)
            .AsNoTracking()
            .Where(b => b.Status == BookingStatus.Pending)
            .OrderBy(b => b.BookingDate)
            .ToListAsync();

        var pendingReview = await _db.ServiceRecords
            .Include(sr => sr.Bike)
            .Include(sr => sr.Mechanic)
            .Include(sr => sr.Tasks)
            .AsNoTracking()
            .Where(sr => !sr.IsReviewedByAdmin)
            .OrderByDescending(sr => sr.ServiceDate)
            .ToListAsync();

        return Ok(new AdminDashboardResponse(
            customers.Count,
            totalServices,
            pending.Count,
            pendingReview.Count,
            pending.Select(BookingsController.ToResponse).ToList(),
            pendingReview.Select(ServiceRecordsController.ToResponse).ToList()
        ));
    }

    private static void AddExpiryAlertIfNeeded(
        List<ExpiringDocumentAlert> alerts,
        Bike bike,
        string docType,
        DateTime? expiryDate,
        DateTime today)
    {
        if (!expiryDate.HasValue) return;
        var days = (expiryDate.Value.Date - today).Days;
        if (days > 30) return;

        alerts.Add(new ExpiringDocumentAlert(
            bike.BikeId,
            bike.BikeNumber,
            $"{bike.Brand} {bike.Model}",
            docType,
            expiryDate.Value.Date,
            days < 0 ? "Expired" : "ExpiringSoon",
            days
        ));
    }
}
