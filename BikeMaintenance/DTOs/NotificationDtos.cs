namespace BikeMaintenance.DTOs;

public record NotificationResponse(
    int NotificationId,
    string UserId,
    int? BikeId,
    string? BikeNumber,
    string? ReminderType,
    string Channel,
    string Title,
    string Message,
    DateTime? DueDate,
    bool IsRead,
    DateTime CreatedAt
);

public record ReminderRunResult(
    int GeneratedCount,
    DateTime EvaluatedAt
);
