using BikeMaintenance.Data;
using BikeMaintenance.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BikeMaintenance.Services;

public interface INotificationService
{
    Task<bool> SendInAppAsync(
        string userId,
        string title,
        string message,
        int? bikeId = null,
        ReminderType? reminderType = null,
        string? reminderKey = null,
        DateTime? dueDate = null);

    Task NotifyRoleAsync(
        string roleName,
        string title,
        string message,
        int? bikeId = null,
        ReminderType? reminderType = null);
}

/// <summary>
/// Persists in-app notifications with optional deduplication via <c>ReminderKey</c>.
/// Extensible for future Email notification channels.
/// </summary>
public class NotificationService : INotificationService
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public NotificationService(AppDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<bool> SendInAppAsync(
        string userId,
        string title,
        string message,
        int? bikeId = null,
        ReminderType? reminderType = null,
        string? reminderKey = null,
        DateTime? dueDate = null)
    {
        if (!string.IsNullOrWhiteSpace(reminderKey))
        {
            var exists = await _db.Notifications.AnyAsync(n => n.ReminderKey == reminderKey);
            if (exists)
            {
                return false;
            }
        }

        _db.Notifications.Add(new Notification
        {
            UserId = userId,
            BikeId = bikeId,
            ReminderType = reminderType,
            Channel = NotificationChannel.InApp,
            Title = title,
            Message = message,
            ReminderKey = reminderKey,
            DueDate = dueDate
        });

        await _db.SaveChangesAsync();
        return true;
    }

    public async Task NotifyRoleAsync(
        string roleName,
        string title,
        string message,
        int? bikeId = null,
        ReminderType? reminderType = null)
    {
        var users = await _userManager.GetUsersInRoleAsync(roleName);
        if (users.Count == 0)
        {
            return;
        }

        foreach (var user in users)
        {
            _db.Notifications.Add(new Notification
            {
                UserId = user.Id,
                BikeId = bikeId,
                ReminderType = reminderType,
                Channel = NotificationChannel.InApp,
                Title = title,
                Message = message
            });
        }

        await _db.SaveChangesAsync();
    }
}
