namespace BikeMaintenance.DTOs;

public record AssignMechanicRequest(
    int BookingId,
    string MechanicId,
    string? Notes
);

public record ReassignMechanicRequest(
    string MechanicId,
    string? Notes
);

public record AssignmentResponse(
    int AssignmentId,
    int BookingId,
    string BookingStatus,
    DateTime BookingDate,
    string ServiceType,
    int BikeId,
    string BikeNumber,
    string BikeBrandModel,
    string CustomerName,
    string MechanicId,
    string MechanicName,
    string AssignedByAdminId,
    string? Notes,
    DateTime AssignedAt
);
