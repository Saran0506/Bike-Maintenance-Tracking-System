namespace BikeMaintenance.DTOs;

public record ServiceTaskInput(
    string TaskType,
    string? Description,
    decimal Cost,
    bool IsCompleted = true
);

public record CreateServiceRecordRequest(
    int? BookingId,
    int BikeId,
    DateTime ServiceDate,
    DateTime? NextServiceDate,
    int? OdometerKm,
    decimal LaborCost,
    string? Notes,
    List<ServiceTaskInput> Tasks
);

public record UpdateServiceRecordRequest(
    DateTime ServiceDate,
    DateTime? NextServiceDate,
    int? OdometerKm,
    decimal LaborCost,
    string? Notes,
    List<ServiceTaskInput> Tasks
);

public record ReviewServiceRecordRequest(
    string? AdminReviewNotes
);

public record ServiceTaskResponse(
    int ServiceTaskId,
    string TaskType,
    string? Description,
    decimal Cost,
    bool IsCompleted
);

public record ServiceRecordResponse(
    int ServiceRecordId,
    int? BookingId,
    int BikeId,
    string BikeNumber,
    string BikeBrandModel,
    string MechanicId,
    string MechanicName,
    DateTime ServiceDate,
    DateTime? NextServiceDate,
    int? OdometerKm,
    decimal LaborCost,
    decimal TasksCost,
    decimal TotalServiceCost,
    string? Notes,
    bool IsReviewedByAdmin,
    string? ReviewedByAdminId,
    DateTime? ReviewedAt,
    string? AdminReviewNotes,
    DateTime CreatedAt,
    List<ServiceTaskResponse> Tasks
);
