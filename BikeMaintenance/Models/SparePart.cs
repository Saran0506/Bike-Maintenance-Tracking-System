namespace BikeMaintenance.Models;

public enum SparePartType
{
    Battery = 0,
    Tyre = 1,
    BrakePad = 2,
    AirFilter = 3
}

/// <summary>
/// Represents a spare part replaced during a <see cref="ServiceRecord"/>.
/// </summary>
public class SparePart
{
    public int SparePartId { get; set; }
    public int ServiceRecordId { get; set; }
    public ServiceRecord? ServiceRecord { get; set; }
    public SparePartType PartType { get; set; }
    public string PartName { get; set; } = string.Empty;
    public int Quantity { get; set; } = 1;
    public decimal UnitCost { get; set; }
    public DateTime ReplacedDate { get; set; } = DateTime.UtcNow;
    public int? WarrantyMonths { get; set; }
}
