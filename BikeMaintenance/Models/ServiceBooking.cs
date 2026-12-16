namespace BikeMaintenance.Models;

public enum BookingStatus
{
    Pending = 0,
    Approved = 1,
    Assigned = 2,
    PendingReview = 3,
    Completed = 4,
    Cancelled = 5,
    Rejected = 6
}

/// <summary>
/// Represents a customer's service booking for a registered bike.
/// </summary>
public class ServiceBooking
{
    public int BookingId { get; set; }
    public int BikeId { get; set; }
    public Bike? Bike { get; set; }
    public string CustomerId { get; set; } = string.Empty;
    public ApplicationUser? Customer { get; set; }
    public DateTime BookingDate { get; set; }
    public string ServiceType { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public string? RejectionReason { get; set; }
    public BookingStatus Status { get; set; } = BookingStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
