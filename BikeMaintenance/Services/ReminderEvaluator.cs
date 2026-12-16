using BikeMaintenance.Data;
using BikeMaintenance.Models;
using Microsoft.EntityFrameworkCore;

namespace BikeMaintenance.Services;

public interface IReminderEvaluator
{
    Task<int> EvaluateAndNotifyAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Evaluates upcoming/overdue maintenance, insurance, RC, and battery replacement reminders.
/// </summary>
public class ReminderEvaluator : IReminderEvaluator
{
    private readonly AppDbContext _db;
    private readonly INotificationService _notifications;

    public ReminderEvaluator(AppDbContext db, INotificationService notifications)
    {
        _db = db;
        _notifications = notifications;
    }

    public async Task<int> EvaluateAndNotifyAsync(CancellationToken cancellationToken = default)
    {
        var today = DateTime.UtcNow.Date;
        var serviceWindow = today.AddDays(15);
        var expiryWindow = today.AddDays(30);
        int generated = 0;

        var bikes = await _db.Bikes.AsNoTracking().ToListAsync(cancellationToken);

        foreach (var bike in bikes)
        {
            if (bike.InsuranceExpiryDate.HasValue && bike.InsuranceExpiryDate.Value.Date <= expiryWindow)
            {
                var due = bike.InsuranceExpiryDate.Value.Date;
                var key = $"{ReminderType.Insurance}:{bike.BikeId}:{due:yyyy-MM-dd}";
                var msg = due < today
                    ? $"Insurance for {bike.BikeNumber} ({bike.Brand} {bike.Model}) expired on {due:yyyy-MM-dd}."
                    : $"Insurance for {bike.BikeNumber} ({bike.Brand} {bike.Model}) expires on {due:yyyy-MM-dd}.";

                if (await _notifications.SendInAppAsync(bike.OwnerId, "Insurance Renewal Reminder", msg, bike.BikeId, ReminderType.Insurance, key, due))
                    generated++;
            }

            if (bike.RcExpiryDate.HasValue && bike.RcExpiryDate.Value.Date <= expiryWindow)
            {
                var due = bike.RcExpiryDate.Value.Date;
                var key = $"{ReminderType.RcRenewal}:{bike.BikeId}:{due:yyyy-MM-dd}";
                var msg = due < today
                    ? $"RC for {bike.BikeNumber} ({bike.Brand} {bike.Model}) expired on {due:yyyy-MM-dd}."
                    : $"RC renewal for {bike.BikeNumber} ({bike.Brand} {bike.Model}) is due on {due:yyyy-MM-dd}.";

                if (await _notifications.SendInAppAsync(bike.OwnerId, "RC Renewal Reminder", msg, bike.BikeId, ReminderType.RcRenewal, key, due))
                    generated++;
            }

            var latestService = await _db.ServiceRecords
                .AsNoTracking()
                .Where(sr => sr.BikeId == bike.BikeId && sr.NextServiceDate.HasValue)
                .OrderByDescending(sr => sr.ServiceDate)
                .FirstOrDefaultAsync(cancellationToken);

            if (latestService?.NextServiceDate is not null && latestService.NextServiceDate.Value.Date <= serviceWindow)
            {
                var due = latestService.NextServiceDate.Value.Date;
                var key = $"{ReminderType.NextService}:{bike.BikeId}:{due:yyyy-MM-dd}";
                var msg = due < today
                    ? $"Next service for {bike.BikeNumber} was due on {due:yyyy-MM-dd}."
                    : $"Upcoming service for {bike.BikeNumber} is due on {due:yyyy-MM-dd}.";

                if (await _notifications.SendInAppAsync(bike.OwnerId, "Next Service Reminder", msg, bike.BikeId, ReminderType.NextService, key, due))
                    generated++;
            }

            var latestBattery = await _db.SpareParts
                .Include(sp => sp.ServiceRecord)
                .AsNoTracking()
                .Where(sp => sp.ServiceRecord != null && sp.ServiceRecord.BikeId == bike.BikeId && sp.PartType == SparePartType.Battery)
                .OrderByDescending(sp => sp.ReplacedDate)
                .FirstOrDefaultAsync(cancellationToken);

            if (latestBattery is not null)
            {
                var due = latestBattery.ReplacedDate.Date.AddMonths(latestBattery.WarrantyMonths ?? 24);
                if (due <= expiryWindow)
                {
                    var key = $"{ReminderType.BatteryReplacement}:{bike.BikeId}:{due:yyyy-MM-dd}";
                    var msg = due < today
                        ? $"Battery replacement for {bike.BikeNumber} was due on {due:yyyy-MM-dd}."
                        : $"Battery replacement check for {bike.BikeNumber} is due on {due:yyyy-MM-dd}.";

                    if (await _notifications.SendInAppAsync(bike.OwnerId, "Battery Replacement Reminder", msg, bike.BikeId, ReminderType.BatteryReplacement, key, due))
                        generated++;
                }
            }
        }

        return generated;
    }
}
