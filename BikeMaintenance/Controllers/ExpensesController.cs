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
public class ExpensesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IExpenseService _expenseService;

    public ExpensesController(AppDbContext db, IExpenseService expenseService)
    {
        _db = db;
        _expenseService = expenseService;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ExpenseResponse>>> GetExpenses(
        [FromQuery] int? bikeId = null,
        [FromQuery] int? year = null,
        [FromQuery] int? month = null)
    {
        await _expenseService.SyncMissingAsync();

        var query = BuildScopedQuery(bikeId);

        if (year.HasValue)
        {
            query = query.Where(e => e.ExpenseDate.Year == year.Value);
        }

        if (month.HasValue)
        {
            query = query.Where(e => e.ExpenseDate.Month == month.Value);
        }

        var expenses = await query.OrderByDescending(e => e.ExpenseDate).ToListAsync();
        return Ok(expenses.Select(ToResponse));
    }

    [HttpGet("summary")]
    public async Task<ActionResult<ExpenseSummaryResponse>> GetSummary(
        [FromQuery] int? bikeId = null,
        [FromQuery] int? year = null)
    {
        await _expenseService.SyncMissingAsync();

        var expenses = await BuildScopedQuery(bikeId).ToListAsync();

        var monthlySource = year.HasValue
            ? expenses.Where(e => e.ExpenseDate.Year == year.Value)
            : expenses;

        var monthly = monthlySource
            .GroupBy(e => new { e.ExpenseDate.Year, e.ExpenseDate.Month })
            .OrderByDescending(g => g.Key.Year)
            .ThenByDescending(g => g.Key.Month)
            .Select(g => new MonthlyExpenseItem(
                g.Key.Year,
                g.Key.Month,
                g.Sum(x => x.ServiceCost),
                g.Sum(x => x.PartsCost),
                g.Sum(x => x.TotalCost)
            ))
            .ToList();

        var yearly = expenses
            .GroupBy(e => e.ExpenseDate.Year)
            .OrderByDescending(g => g.Key)
            .Select(g => new YearlyExpenseItem(
                g.Key,
                g.Sum(x => x.ServiceCost),
                g.Sum(x => x.PartsCost),
                g.Sum(x => x.TotalCost)
            ))
            .ToList();

        return Ok(new ExpenseSummaryResponse(
            expenses.Sum(e => e.ServiceCost),
            expenses.Sum(e => e.PartsCost),
            expenses.Sum(e => e.TotalCost),
            monthly,
            yearly
        ));
    }

    private IQueryable<Expense> BuildScopedQuery(int? bikeId)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isAdmin = User.IsInRole(AppRoles.ServiceAdmin);

        var query = _db.Expenses
            .Include(e => e.Bike)
            .Include(e => e.ServiceRecord)
            .AsNoTracking();

        if (!isAdmin)
        {
            query = query.Where(e => e.OwnerId == currentUserId && e.ServiceRecord != null && e.ServiceRecord.IsReviewedByAdmin);
        }

        if (bikeId.HasValue)
        {
            query = query.Where(e => e.BikeId == bikeId.Value);
        }

        return query;
    }

    private static ExpenseResponse ToResponse(Expense e) =>
        new(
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
        );
}
