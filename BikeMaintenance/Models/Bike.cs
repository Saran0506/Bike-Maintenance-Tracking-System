namespace BikeMaintenance.Models;

/// <summary>
/// Represents a registered bike owned by a Customer.
/// </summary>
public class Bike
{
    public int BikeId { get; set; }
    public string OwnerId { get; set; } = string.Empty;
    public ApplicationUser? Owner { get; set; }
    public string BikeNumber { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public DateTime PurchaseDate { get; set; }
    public DateTime? InsuranceExpiryDate { get; set; }
    public DateTime? RcExpiryDate { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
