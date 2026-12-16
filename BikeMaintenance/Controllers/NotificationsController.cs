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
[Authorize(Roles = $"{AppRoles.Customer},{AppRoles.Mechanic},{AppRoles.ServiceAdmin}")]
public class NotificationsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IReminderEvaluator _reminderEvaluator;

    public NotificationsController(AppDbContext db, IReminderEvaluator reminderEvaluator)
    {
        _db = db;
        _reminderEvaluator = reminderEvaluator;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<NotificationResponse>>> GetMyNotifications([FromQuery] bool unreadOnly = false)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        var query = _db.Notifications
            .Include(n => n.Bike)
            .AsNoTracking()
            .Where(n => n.UserId == userId);

        if (unreadOnly)
        {
            query = query.Where(n => !n.IsRead);
        }

        var items = await query.OrderByDescending(n => n.CreatedAt).ToListAsync();
        return Ok(items.Select(n => new NotificationResponse(
            n.NotificationId,
            n.UserId,
            n.BikeId,
            n.Bike?.BikeNumber,
            n.ReminderType?.ToString(),
            n.Channel.ToString(),
            n.Title,
            n.Message,
            n.DueDate,
            n.IsRead,
            n.CreatedAt
        )));
    }

    [HttpGet("unread-count")]
    public async Task<ActionResult<object>> GetUnreadCount()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var count = await _db.Notifications.CountAsync(n => n.UserId == userId && !n.IsRead);
        return Ok(new { unreadCount = count });
    }

    [HttpPut("{id:int}/read")]
    public async Task<IActionResult> MarkAsRead(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var notification = await _db.Notifications.FirstOrDefaultAsync(n => n.NotificationId == id && n.UserId == userId);
        if (notification is null)
        {
            return NotFound(new { message = "Notification not found." });
        }

        notification.IsRead = true;
        await _db.SaveChangesAsync();
        return Ok(new { message = "Notification marked as read." });
    }

    [HttpPut("read-all")]
    public async Task<IActionResult> MarkAllAsRead()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var unread = await _db.Notifications.Where(n => n.UserId == userId && !n.IsRead).ToListAsync();
        foreach (var item in unread)
        {
            item.IsRead = true;
        }

        await _db.SaveChangesAsync();
        return Ok(new { updatedCount = unread.Count });
    }

    [HttpPost("evaluate-reminders")]
    [Authorize(Roles = AppRoles.ServiceAdmin)]
    public async Task<ActionResult<ReminderRunResult>> EvaluateReminders(CancellationToken cancellationToken)
    {
        var count = await _reminderEvaluator.EvaluateAndNotifyAsync(cancellationToken);
        return Ok(new ReminderRunResult(count, DateTime.UtcNow));
    }
}
