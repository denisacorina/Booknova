using Booknova.Application.Common.Interfaces;
using Booknova.Application.Reports.Queries.GetClientRetentionReport;
using Booknova.Application.Reports.Queries.GetRevenueReport;
using Booknova.Domain.Bookings.Enums;
using Booknova.Domain.Clients.Enums;
using Microsoft.EntityFrameworkCore;

namespace Booknova.Infrastructure.Persistence.Repositories;

public class ReportRepository(AppDbContext db) : IReportRepository
{
    public async Task<RevenueReportDto> GetRevenueReportAsync(
        Guid tenantId, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var fromUtc = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var toUtc   = to.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);

        // Pull bookings in range with their slots (tenant filter applied via global query filter)
        var bookings = await db.Bookings
            .Include(b => b.Slots)
            .Where(b => b.TimeSlot.Start >= fromUtc && b.TimeSlot.Start <= toUtc)
            .ToListAsync(ct);

        var totalBookings    = bookings.Count;
        var completedCount   = bookings.Count(b => b.Status == BookingStatus.Completed);
        var cancelledCount   = bookings.Count(b => b.Status == BookingStatus.Cancelled);
        var noShowCount      = bookings.Count(b => b.Status == BookingStatus.NoShow);

        var completedBookings = bookings.Where(b => b.Status == BookingStatus.Completed).ToList();

        var totalRevenue = completedBookings.Sum(b => b.TotalPrice.Amount);

        var periodDays = Math.Max(1, (to.DayNumber - from.DayNumber) + 1);
        var averageRevenuePerDay = totalRevenue / periodDays;

        var nonCancelled = bookings.Count(b => b.Status != BookingStatus.Cancelled);
        var completionRate = nonCancelled > 0
            ? Math.Round(completedCount * 100m / nonCancelled, 1)
            : 0m;

        // Daily breakdown
        var dailyMap = new Dictionary<DateOnly, (decimal Revenue, int Count)>();
        for (var d = from; d <= to; d = d.AddDays(1))
            dailyMap[d] = (0m, 0);

        foreach (var b in bookings)
        {
            var day = DateOnly.FromDateTime(b.TimeSlot.Start);
            if (!dailyMap.TryGetValue(day, out var existing)) continue;
            var rev = b.Status == BookingStatus.Completed ? b.TotalPrice.Amount : 0m;
            dailyMap[day] = (existing.Revenue + rev, existing.Count + 1);
        }

        var dailyBreakdown = dailyMap
            .OrderBy(x => x.Key)
            .Select(x => new DailyRevenueDto(x.Key, x.Value.Revenue, x.Value.Count))
            .ToList();

        // Top services — aggregate slots from completed bookings
        var slotServiceIds = completedBookings
            .SelectMany(b => b.Slots)
            .Select(s => s.ServiceId)
            .Distinct()
            .ToList();

        var serviceNames = await db.Services
            .Where(s => slotServiceIds.Contains(s.Id))
            .Select(s => new { s.Id, s.Name })
            .ToListAsync(ct);

        var serviceNameMap = serviceNames.ToDictionary(s => s.Id, s => s.Name);

        var serviceTotals = completedBookings
            .SelectMany(b => b.Slots)
            .GroupBy(s => s.ServiceId)
            .Select(g => new
            {
                ServiceId = g.Key,
                Revenue   = g.Sum(s => s.Price.Amount),
                Bookings  = g.Count()
            })
            .OrderByDescending(x => x.Revenue)
            .Take(10)
            .Select(x => new ServiceRevenueDto(
                x.ServiceId,
                serviceNameMap.TryGetValue(x.ServiceId, out var name) ? name : "Service",
                x.Revenue,
                x.Bookings))
            .ToList();

        // Top employees — from all bookings (use completed for revenue)
        var employeeIds = bookings.Select(b => b.EmployeeId).Distinct().ToList();

        var employeeNames = await db.Employees
            .Where(e => employeeIds.Contains(e.Id))
            .Select(e => new { e.Id, FullName = e.FirstName + " " + e.LastName })
            .ToListAsync(ct);

        var employeeNameMap = employeeNames.ToDictionary(e => e.Id, e => e.FullName);

        var employeeTotals = bookings
            .GroupBy(b => b.EmployeeId)
            .Select(g => new
            {
                EmployeeId = g.Key,
                Revenue    = g.Where(b => b.Status == BookingStatus.Completed).Sum(b => b.TotalPrice.Amount),
                Bookings   = g.Count()
            })
            .OrderByDescending(x => x.Revenue)
            .Take(10)
            .Select(x => new EmployeeRevenueDto(
                x.EmployeeId,
                employeeNameMap.TryGetValue(x.EmployeeId, out var name) ? name : "Employee",
                x.Revenue,
                x.Bookings))
            .ToList();

        return new RevenueReportDto(
            totalRevenue,
            averageRevenuePerDay,
            totalBookings,
            completedCount,
            cancelledCount,
            noShowCount,
            completionRate,
            dailyBreakdown.AsReadOnly(),
            serviceTotals.AsReadOnly(),
            employeeTotals.AsReadOnly());
    }

    public async Task<ClientRetentionReportDto> GetClientRetentionReportAsync(
        Guid tenantId, CancellationToken ct = default)
    {
        var now      = DateTime.UtcNow;
        var today    = DateOnly.FromDateTime(now);
        var day90Ago = today.AddDays(-90);
        var day60Ago = today.AddDays(-60);
        var day30Ago = today.AddDays(-30);
        var monthStart = new DateOnly(today.Year, today.Month, 1);

        var day90UtcStart = day90Ago.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var day60UtcStart = day60Ago.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var day30UtcStart = day30Ago.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var monthUtcStart = monthStart.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        // All bookings in last 90 days
        var recentBookings = await db.Bookings
            .Where(b => b.TimeSlot.Start >= day90UtcStart
                     && b.Status != BookingStatus.Cancelled)
            .Select(b => new { b.ClientId, b.TimeSlot.Start })
            .ToListAsync(ct);

        // Total active clients (at least one booking in last 90 days)
        var activeClientIds = recentBookings
            .Select(b => b.ClientId)
            .Distinct()
            .ToHashSet();

        // New clients this month — clients whose FIRST-EVER booking is in the current month
        var newThisMonthClientIds = await db.Bookings
            .Where(b => b.Status != BookingStatus.Cancelled)
            .GroupBy(b => b.ClientId)
            .Where(g => g.Min(b => b.TimeSlot.Start) >= monthUtcStart)
            .Select(g => g.Key)
            .ToListAsync(ct);

        // Returned clients this month: booked this month AND had a gap of 30+ days before that booking
        var thisMonthClientIds = recentBookings
            .Where(b => b.Start >= monthUtcStart)
            .Select(b => b.ClientId)
            .Distinct()
            .ToHashSet();

        var returnedCount = 0;
        foreach (var clientId in thisMonthClientIds)
        {
            if (newThisMonthClientIds.Contains(clientId)) continue; // new client, not returned

            // Find the last booking before this month
            var prevBookingDate = await db.Bookings
                .Where(b => b.ClientId == clientId
                         && b.Status != BookingStatus.Cancelled
                         && b.TimeSlot.Start < monthUtcStart)
                .MaxAsync(b => (DateTime?)b.TimeSlot.Start, ct);

            if (prevBookingDate.HasValue
                && (monthUtcStart - prevBookingDate.Value).TotalDays >= 30)
            {
                returnedCount++;
            }
        }

        // Churned clients: had a booking in prior period (60-90 days ago) but NOT in last 60 days
        var prior90To60ClientIds = recentBookings
            .Where(b => b.Start < day60UtcStart) // between 90-60 days ago
            .Select(b => b.ClientId)
            .Distinct()
            .ToHashSet();

        var last60ClientIds = recentBookings
            .Where(b => b.Start >= day60UtcStart)
            .Select(b => b.ClientId)
            .Distinct()
            .ToHashSet();

        var churnedClients = prior90To60ClientIds.Count(id => !last60ClientIds.Contains(id));

        // Retention rate: of clients who booked in the month before last month, what % booked this month too
        var prevMonthStart = monthStart.AddMonths(-1);
        var prevMonthEnd   = monthStart.AddDays(-1);
        var prevMonthUtcStart = prevMonthStart.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var prevMonthUtcEnd   = prevMonthEnd.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);

        var prevMonthClientIds = await db.Bookings
            .Where(b => b.TimeSlot.Start >= prevMonthUtcStart
                     && b.TimeSlot.Start <= prevMonthUtcEnd
                     && b.Status != BookingStatus.Cancelled)
            .Select(b => b.ClientId)
            .Distinct()
            .ToListAsync(ct);

        var retainedCount = prevMonthClientIds.Count(id => thisMonthClientIds.Contains(id));
        var retentionRate = prevMonthClientIds.Count > 0
            ? Math.Round(retainedCount * 100m / prevMonthClientIds.Count, 1)
            : 0m;

        // Segments by VipLevel
        var clients = await db.Clients
            .Where(c => activeClientIds.Contains(c.Id))
            .Select(c => new { c.Id, c.VipLevel, c.IsBlacklisted })
            .ToListAsync(ct);

        // At-risk: no booking in last 30 days but had one in 30-90 days
        var last30ClientIds = recentBookings
            .Where(b => b.Start >= day30UtcStart)
            .Select(b => b.ClientId)
            .Distinct()
            .ToHashSet();

        var atRiskIds = activeClientIds.Where(id => !last30ClientIds.Contains(id)).ToHashSet();

        var vipCount      = clients.Count(c => c.VipLevel >= VipLevel.Silver);
        var regularCount  = clients.Count(c => c.VipLevel == VipLevel.Regular && !atRiskIds.Contains(c.Id) && !newThisMonthClientIds.Contains(c.Id));
        var atRiskCount   = clients.Count(c => atRiskIds.Contains(c.Id));
        var newCount      = newThisMonthClientIds.Count;
        var inactiveCount = churnedClients;

        var segments = new List<ClientSegmentDto>
        {
            new("VIP",      vipCount),
            new("Regular",  regularCount),
            new("At-Risk",  atRiskCount),
            new("New",      newCount),
            new("Inactive", inactiveCount),
        };

        return new ClientRetentionReportDto(
            TotalActiveClients:       activeClientIds.Count,
            NewClientsThisMonth:      newThisMonthClientIds.Count,
            ReturnedClientsThisMonth: returnedCount,
            ChurnedClients:           churnedClients,
            RetentionRate:            retentionRate,
            Segments:                 segments.AsReadOnly());
    }
}
