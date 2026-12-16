namespace BikeMaintenance.DTOs;

public record CreateSparePartRequest(
    int ServiceRecordId,
    string PartType,
    string PartName,
    int Quantity,
    decimal UnitCost,
    DateTime? ReplacedDate,
    int? WarrantyMonths
);

public record SparePartResponse(
    int SparePartId,
    int ServiceRecordId,
    int BikeId,
    string BikeNumber,
    string PartType,
    string PartName,
    int Quantity,
    decimal UnitCost,
    decimal TotalCost,
    DateTime ReplacedDate,
    int? WarrantyMonths
);
