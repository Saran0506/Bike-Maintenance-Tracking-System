using BikeMaintenance.Data;
using BikeMaintenance.Models;
using Microsoft.EntityFrameworkCore;

namespace BikeMaintenance.Services;

public interface IExpenseService
{
    Task SyncForServiceRecordAsync(int serviceRecordId);
    Task SyncMissingAsync();
}

/// <summary>
/// Computes and synchronizes <see cref="Expense"/> records from service tasks, labor, and spare parts.
/// </summary>
public class ExpenseService : IExpenseService
{
    private readonly AppDbContext _db;

    public ExpenseService(AppDbContext db)
    {
        _db = db;
    }

    public async Task SyncForServiceRecordAsync(int serviceRecordId)
    {
        var record = await _db.ServiceRecords
            .Include(sr => sr.Bike)
            .Include(sr => sr.Tasks)
            .FirstOrDefaultAsync(sr => sr.ServiceRecordId == serviceRecordId);

        if (record is null || record.Bike is null)
        {
            return;
        }

        var serviceCost = record.LaborCost + record.Tasks.Sum(t => t.Cost);
        var parts = await _db.SpareParts
            .Where(sp => sp.ServiceRecordId == serviceRecordId)
            .ToListAsync();
        var partsCost = parts.Sum(sp => sp.Quantity * sp.UnitCost);

        var expense = await _db.Expenses.FirstOrDefaultAsync(e => e.ServiceRecordId == serviceRecordId);
        if (expense is null)
        {
            expense = new Expense
            {
                ServiceRecordId = record.ServiceRecordId,
                BikeId = record.BikeId,
                OwnerId = record.Bike.OwnerId
            };
            _db.Expenses.Add(expense);
        }

        expense.ServiceCost = serviceCost;
        expense.PartsCost = partsCost;
        expense.TotalCost = serviceCost + partsCost;
        expense.ExpenseDate = record.ServiceDate;

        await _db.SaveChangesAsync();
    }

    public async Task SyncMissingAsync()
    {
        var existingRecordIds = await _db.Expenses.Select(e => e.ServiceRecordId).ToListAsync();
        var missingIds = await _db.ServiceRecords
            .Where(sr => !existingRecordIds.Contains(sr.ServiceRecordId))
            .Select(sr => sr.ServiceRecordId)
            .ToListAsync();

        foreach (var id in missingIds)
        {
            await SyncForServiceRecordAsync(id);
        }
    }
}
