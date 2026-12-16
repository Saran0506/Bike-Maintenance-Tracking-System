namespace BikeMaintenance.DTOs;

public record ExpiringDocumentAlert(
    int BikeId,
    string BikeNumber,
    string BikeBrandModel,
    string DocumentType,
    DateTime ExpiryDate,
    string Status,
    int DaysRemaining
);

public record CustomerDashboardResponse(
    int TotalBikes,
    int UpcomingServicesCount,
    int ExpiringDocumentsCount,
    List<ExpiringDocumentAlert> ExpiringDocuments,
    List<BookingResponse> UpcomingServices,
    List<ExpenseResponse> RecentExpenses
);

public record MechanicDashboardResponse(
    int AssignedJobsCount,
    int CompletedJobsCount,
    List<AssignmentResponse> AssignedJobs,
    List<ServiceRecordResponse> CompletedJobs
);

public record AdminDashboardResponse(
    int TotalCustomers,
    int TotalServices,
    int PendingBookingsCount,
    int PendingReviewServicesCount,
    List<BookingResponse> PendingBookings,
    List<ServiceRecordResponse> PendingReviewServices
);
