namespace BikeMaintenance.DTOs;

public record CreateBikeRequest(
    string BikeNumber,
    string Brand,
    string Model,
    DateTime PurchaseDate,
    DateTime? InsuranceExpiryDate,
    DateTime? RcExpiryDate,
    string? OwnerId = null
);

public record UpdateBikeRequest(
    string BikeNumber,
    string Brand,
    string Model,
    DateTime PurchaseDate,
    DateTime? InsuranceExpiryDate,
    DateTime? RcExpiryDate
);

public record BikeResponse(
    int BikeId,
    string OwnerId,
    string OwnerName,
    string BikeNumber,
    string Brand,
    string Model,
    DateTime PurchaseDate,
    DateTime? InsuranceExpiryDate,
    string InsuranceStatus,
    int? DaysToInsuranceExpiry,
    DateTime? RcExpiryDate,
    string RcStatus,
    int? DaysToRcExpiry,
    DateTime CreatedAt
);
