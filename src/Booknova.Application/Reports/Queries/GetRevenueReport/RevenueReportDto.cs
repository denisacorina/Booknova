namespace Booknova.Application.Reports.Queries.GetRevenueReport;

public sealed record RevenueReportDto(
    decimal TotalRevenue,
    decimal AverageRevenuePerDay,
    int TotalBookings,
    int CompletedBookings,
    int CancelledBookings,
    int NoShowBookings,
    decimal CompletionRate,
    IReadOnlyList<DailyRevenueDto> DailyBreakdown,
    IReadOnlyList<ServiceRevenueDto> TopServices,
    IReadOnlyList<EmployeeRevenueDto> TopEmployees
);

public sealed record DailyRevenueDto(DateOnly Date, decimal Revenue, int Bookings);
public sealed record ServiceRevenueDto(Guid ServiceId, string ServiceName, decimal Revenue, int Bookings);
public sealed record EmployeeRevenueDto(Guid EmployeeId, string EmployeeName, decimal Revenue, int Bookings);
