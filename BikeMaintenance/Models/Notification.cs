namespace BikeMaintenance.Models;

public enum ReminderType
{
    NextService = 0,
    Insurance = 1,
    RcRenewal = 2,
    BatteryReplacement = 3
}

public enum NotificationChannel
{
    InApp = 0,
    Email = 1
}

/// <summary>
/// Represents an in-app (or future email) notification delivered to a user.
/// </summary>
public class Notification
{
    public int NotificationId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }
    public int? BikeId { get; set; }
    public Bike? Bike { get; set; }
    public ReminderType? ReminderType { get; set; }
    public NotificationChannel Channel { get; set; } = NotificationChannel.InApp;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? ReminderKey { get; set; }
    public DateTime? DueDate { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
