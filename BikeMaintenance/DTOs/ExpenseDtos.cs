namespace BikeMaintenance.DTOs;

public record ExpenseResponse(
    int ExpenseId,
    int ServiceRecordId,
    int BikeId,
    string BikeNumber,
    string BikeBrandModel,
    string OwnerId,
    decimal ServiceCost,
    decimal PartsCost,
    decimal TotalCost,
    DateTime ExpenseDate
);

public record MonthlyExpenseItem(
    int Year,
    int Month,
    decimal ServiceCost,
    decimal PartsCost,
    decimal TotalCost
);

public record YearlyExpenseItem(
    int Year,
    decimal ServiceCost,
    decimal PartsCost,
    decimal TotalCost
);

public record ExpenseSummaryResponse(
    decimal TotalServiceCost,
    decimal TotalPartsCost,
    decimal GrandTotal,
    List<MonthlyExpenseItem> MonthlyBreakdown,
    List<YearlyExpenseItem> YearlyBreakdown
);
