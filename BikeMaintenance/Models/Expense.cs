namespace BikeMaintenance.Models;

/// <summary>
/// Tracks calculated service and spare-parts costs for a <see cref="ServiceRecord"/>.
/// </summary>
public class Expense
{
    public int ExpenseId { get; set; }
    public int ServiceRecordId { get; set; }
    public ServiceRecord? ServiceRecord { get; set; }
    public int BikeId { get; set; }
    public Bike? Bike { get; set; }
    public string OwnerId { get; set; } = string.Empty;
    public ApplicationUser? Owner { get; set; }
    public decimal ServiceCost { get; set; }
    public decimal PartsCost { get; set; }
    public decimal TotalCost { get; set; }
    public DateTime ExpenseDate { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
