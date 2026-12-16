namespace BikeMaintenance.Models;

/// <summary>
/// Links an approved <see cref="ServiceBooking"/> to an assigned Mechanic.
/// </summary>
public class MechanicAssignment
{
    public int AssignmentId { get; set; }
    public int BookingId { get; set; }
    public ServiceBooking? Booking { get; set; }
    public string MechanicId { get; set; } = string.Empty;
    public ApplicationUser? Mechanic { get; set; }
    public string AssignedByAdminId { get; set; } = string.Empty;
    public ApplicationUser? AssignedByAdmin { get; set; }
    public string? Notes { get; set; }
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
}
