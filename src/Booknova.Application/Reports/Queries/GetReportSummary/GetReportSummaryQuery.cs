using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Reports.Queries.GetReportSummary;

public sealed record GetReportSummaryQuery(Guid SalonId, DateOnly From, DateOnly To)
    : IRequest<Result<ReportSummaryDto>>;

public sealed record ReportSummaryDto(
    decimal TotalRevenue,
    int TotalBookings,
    int CompletedCount,
    int CancelledCount,
    int NoShowCount,
    int PendingCount,
    int ConfirmedCount,
    decimal PreviousPeriodRevenue,
    decimal? GrowthPercent,
    IList<DailyRevenueDto> DailyRevenue,
    IList<TopServiceDto> TopServices,
    IList<EmployeePerformanceDto> EmployeePerformance);

public sealed record DailyRevenueDto(DateOnly Date, decimal Revenue, int BookingCount);
public sealed record TopServiceDto(string ServiceName, int Count, decimal Revenue);
public sealed record EmployeePerformanceDto(string EmployeeName, int Bookings, int Completed, int NoShows, decimal Revenue);
