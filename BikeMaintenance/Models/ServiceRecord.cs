namespace BikeMaintenance.Models;

public enum ServiceTaskType
{
    OilChange = 0,
    BrakeService = 1,
    ChainLubrication = 2,
    GeneralService = 3
}

/// <summary>
/// Represents a completed or in-progress maintenance service record for a bike.
/// </summary>
public class ServiceRecord
{
    public int ServiceRecordId { get; set; }
    public int? BookingId { get; set; }
    public ServiceBooking? Booking { get; set; }
    public int BikeId { get; set; }
    public Bike? Bike { get; set; }
    public string MechanicId { get; set; } = string.Empty;
    public ApplicationUser? Mechanic { get; set; }
    public DateTime ServiceDate { get; set; } = DateTime.UtcNow;
    public DateTime? NextServiceDate { get; set; }
    public int? OdometerKm { get; set; }
    public decimal LaborCost { get; set; }
    public string? Notes { get; set; }
    public bool IsReviewedByAdmin { get; set; }
    public string? ReviewedByAdminId { get; set; }
    public ApplicationUser? ReviewedByAdmin { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? AdminReviewNotes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ServiceTask> Tasks { get; set; } = new List<ServiceTask>();
}

/// <summary>
/// Individual maintenance task performed as part of a <see cref="ServiceRecord"/>.
/// </summary>
public class ServiceTask
{
    public int ServiceTaskId { get; set; }
    public int ServiceRecordId { get; set; }
    public ServiceRecord? ServiceRecord { get; set; }
    public ServiceTaskType TaskType { get; set; }
    public string? Description { get; set; }
    public decimal Cost { get; set; }
    public bool IsCompleted { get; set; } = true;
}
