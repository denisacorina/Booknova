using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Bookings.Enums;
using MediatR;

namespace Booknova.Application.Reports.Queries.GetReportSummary;

public sealed class GetReportSummaryQueryHandler(
    IBookingRepository bookingRepository,
    IServiceRepository serviceRepository)
    : IRequestHandler<GetReportSummaryQuery, Result<ReportSummaryDto>>
{
    public async Task<Result<ReportSummaryDto>> Handle(GetReportSummaryQuery request, CancellationToken ct)
    {
        var bookings = await bookingRepository.GetBySalonAndDateRangeAsync(request.SalonId, request.From, request.To, ct);

        // Daily revenue buckets
        var dailyMap = new Dictionary<DateOnly, (decimal Revenue, int Count)>();
        for (var d = request.From; d <= request.To; d = d.AddDays(1))
            dailyMap[d] = (0m, 0);

        // Service counts for top services
        var serviceTotals = new Dictionary<Guid, (int Count, decimal Revenue)>();

        int completed = 0, cancelled = 0, noShow = 0, pending = 0, confirmed = 0;

        foreach (var b in bookings)
        {
            var day = DateOnly.FromDateTime(b.TimeSlot.Start);
            var isRevenue = b.Status == BookingStatus.Completed;

            switch (b.Status)
            {
                case BookingStatus.Completed:  completed++;  break;
                case BookingStatus.Cancelled:  cancelled++;  break;
                case BookingStatus.NoShow:     noShow++;     break;
                case BookingStatus.Pending:    pending++;    break;
                case BookingStatus.Confirmed:  confirmed++;  break;
            }

            if (dailyMap.TryGetValue(day, out var existing))
            {
                var rev = isRevenue ? b.TotalPrice.Amount : 0m;
                dailyMap[day] = (existing.Revenue + rev, existing.Count + 1);
            }

            if (isRevenue)
            {
                foreach (var slot in b.Slots)
                {
                    if (!serviceTotals.TryGetValue(slot.ServiceId, out var st))
                        st = (0, 0m);
                    serviceTotals[slot.ServiceId] = (st.Count + 1, st.Revenue + slot.Price.Amount);
                }
            }
        }

        // Resolve service names
        var topServices = new List<TopServiceDto>();
        foreach (var (serviceId, (count, revenue)) in serviceTotals.OrderByDescending(x => x.Value.Revenue).Take(8))
        {
            var svc = await serviceRepository.GetByIdAsync(serviceId, ct);
            topServices.Add(new TopServiceDto(svc?.Name ?? "Service", count, revenue));
        }

        var totalRevenue = dailyMap.Values.Sum(x => x.Revenue);

        // Previous period for comparison
        var periodDays = (request.To.DayNumber - request.From.DayNumber) + 1;
        var prevFrom = request.From.AddDays(-periodDays);
        var prevTo   = request.From.AddDays(-1);
        var prevBookings = await bookingRepository.GetBySalonAndDateRangeAsync(request.SalonId, prevFrom, prevTo, ct);
        var prevRevenue  = prevBookings.Where(b => b.Status == BookingStatus.Completed).Sum(b => b.TotalPrice.Amount);

        decimal? growth = prevRevenue > 0
            ? Math.Round((totalRevenue - prevRevenue) / prevRevenue * 100, 1)
            : null;

        var dailyRevenue = dailyMap
            .OrderBy(x => x.Key)
            .Select(x => new DailyRevenueDto(x.Key, x.Value.Revenue, x.Value.Count))
            .ToList();

        return Result.Success(new ReportSummaryDto(
            totalRevenue,
            bookings.Count,
            completed, cancelled, noShow, pending, confirmed,
            prevRevenue, growth,
            dailyRevenue, topServices));
    }
}
