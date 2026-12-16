namespace BikeMaintenance.DTOs;

public record CreateBookingRequest(
    int BikeId,
    DateTime BookingDate,
    string ServiceType,
    string? Notes
);

public record UpdateBookingStatusRequest(
    int BookingId,
    string Status,
    string? Reason = null
);

public record BookingResponse(
    int BookingId,
    int BikeId,
    string BikeNumber,
    string BikeBrandModel,
    string CustomerId,
    string CustomerName,
    DateTime BookingDate,
    string ServiceType,
    string? Notes,
    string? RejectionReason,
    string Status,
    DateTime CreatedAt,
    DateTime? UpdatedAt
);
