using Booknova.BookingService.Domain;
using Booknova.BookingService.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Booknova.BookingService.Application;

public sealed class BookingQueryService(BookingDbContext db, CurrentRequestContext requestContext)
{
    public async Task<OperationResult<BookingPageResponse>> GetBookingsAsync(
        Guid salonId,
        DateOnly date,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var tenantId = requestContext.TenantId;
        var dayStart = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var dayEnd = date.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);
        var query = db.Bookings.AsNoTracking()
            .Include(booking => booking.Slots)
            .Where(booking => booking.TenantId == tenantId &&
                              booking.SalonId == salonId &&
                              booking.StartsAtUtc >= dayStart &&
                              booking.StartsAtUtc <= dayEnd);

        if (requestContext.Roles.Contains("Employee") && requestContext.UserId.HasValue)
        {
            var employeeId = await db.Employees.AsNoTracking()
                .Where(employee => employee.TenantId == tenantId && employee.UserId == requestContext.UserId)
                .Select(employee => (Guid?)employee.Id)
                .SingleOrDefaultAsync(cancellationToken);
            query = employeeId.HasValue
                ? query.Where(booking => booking.EmployeeId == employeeId.Value)
                : query.Where(_ => false);
        }

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var totalCount = await query.CountAsync(cancellationToken);
        var bookings = await query.OrderBy(booking => booking.StartsAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var clientIds = bookings.Select(booking => booking.ClientId).Distinct().ToArray();
        var employeeIds = bookings.Select(booking => booking.EmployeeId).Distinct().ToArray();
        var serviceIds = bookings.SelectMany(booking => booking.Slots).Select(slot => slot.ServiceId).Distinct().ToArray();
        var clients = await db.Clients.AsNoTracking().Where(item => item.TenantId == tenantId && clientIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        var employees = await db.Employees.AsNoTracking().Where(item => item.TenantId == tenantId && employeeIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        var services = await db.Services.AsNoTracking().Where(item => item.TenantId == tenantId && serviceIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, cancellationToken);

        var items = bookings.Select(booking => new BookingSummaryResponse(
            booking.Id,
            booking.SalonId,
            booking.EmployeeId,
            booking.Slots.Select(slot => slot.ServiceId).ToList(),
            clients.GetValueOrDefault(booking.ClientId)?.FullName ?? "Client",
            string.Join(" + ", booking.Slots.Select(slot => services.GetValueOrDefault(slot.ServiceId)?.Name ?? "Service")),
            employees.GetValueOrDefault(booking.EmployeeId)?.FullName ?? "Team member",
            booking.StartsAtUtc,
            booking.EndsAtUtc,
            booking.Status.ToString(),
            booking.TotalAmount,
            booking.AdvancePaymentRequired,
            booking.AdvancePaymentAmount,
            booking.AdvancePaymentStatus.ToString())).ToList();

        return OperationResult<BookingPageResponse>.Success(new BookingPageResponse(items, totalCount, page, pageSize));
    }

    public async Task<OperationResult<IList<AvailableSlotResponse>>> GetAvailableSlotsAsync(
        Guid employeeId,
        Guid? serviceId,
        IList<Guid>? serviceIds,
        Guid? locationId,
        DateOnly date,
        CancellationToken cancellationToken)
    {
        var tenantId = requestContext.TenantId;
        var employee = await db.Employees.AsNoTracking()
            .SingleOrDefaultAsync(item => item.TenantId == tenantId && item.Id == employeeId, cancellationToken);
        if (employee is null)
            return OperationResult<IList<AvailableSlotResponse>>.Fail(OperationError.NotFound, "Employee not found.");

        var selectedServiceIds = serviceIds is { Count: > 0 }
            ? serviceIds.Distinct().ToList()
            : serviceId.HasValue ? [serviceId.Value] : [];
        if (selectedServiceIds.Count == 0)
            return OperationResult<IList<AvailableSlotResponse>>.Fail(OperationError.Validation, "At least one service is required.");

        var services = await db.Services.AsNoTracking()
            .Where(item => item.TenantId == tenantId && selectedServiceIds.Contains(item.Id))
            .ToListAsync(cancellationToken);
        if (services.Count != selectedServiceIds.Count)
            return OperationResult<IList<AvailableSlotResponse>>.Fail(OperationError.NotFound, "Service not found.");
        if (services.Any(item => !item.IsActive))
            return OperationResult<IList<AvailableSlotResponse>>.Success([]);

        var schedules = await db.EmployeeSchedules.AsNoTracking()
            .Where(item => item.TenantId == tenantId && item.EmployeeId == employeeId && item.Day == date.DayOfWeek)
            .ToListAsync(cancellationToken);
        var schedule = schedules.FirstOrDefault(item => !locationId.HasValue || item.LocationId == locationId.Value)
            ?? schedules.FirstOrDefault();
        if (schedule is null)
            return OperationResult<IList<AvailableSlotResponse>>.Success([]);

        var breaks = await db.EmployeeBreaks.AsNoTracking()
            .Where(item => item.TenantId == tenantId && item.ScheduleId == schedule.Id)
            .ToListAsync(cancellationToken);
        var dayStart = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var dayEnd = date.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);
        var bookings = await db.Bookings.AsNoTracking()
            .Where(item => item.TenantId == tenantId && item.EmployeeId == employeeId &&
                           item.Status != BookingStatus.Cancelled && item.StartsAtUtc >= dayStart && item.StartsAtUtc <= dayEnd)
            .Select(item => new { item.StartsAtUtc, item.EndsAtUtc })
            .ToListAsync(cancellationToken);
        var blockedSlots = await db.BlockedSlots.AsNoTracking()
            .Where(item => item.TenantId == tenantId && item.SalonId == employee.SalonId &&
                           (item.EmployeeId == null || item.EmployeeId == employeeId) &&
                           item.StartsAtUtc < dayEnd && item.EndsAtUtc > dayStart)
            .ToListAsync(cancellationToken);

        var durationMinutes = services.Sum(item => item.TotalDurationMinutes);
        var now = DateTime.UtcNow;
        var current = date.ToDateTime(schedule.StartsAt, DateTimeKind.Utc);
        var scheduleEnd = date.ToDateTime(schedule.EndsAt, DateTimeKind.Utc);
        var result = new List<AvailableSlotResponse>();

        while (current.AddMinutes(durationMinutes) <= scheduleEnd)
        {
            var end = current.AddMinutes(durationMinutes);
            var overlapsBooking = bookings.Any(item => current < item.EndsAtUtc && end > item.StartsAtUtc);
            var overlapsBreak = breaks.Any(item =>
                current < date.ToDateTime(item.EndsAt, DateTimeKind.Utc) &&
                end > date.ToDateTime(item.StartsAt, DateTimeKind.Utc));
            var overlapsBlock = blockedSlots.Any(item => current < item.EndsAtUtc && end > item.StartsAtUtc);
            var hasHold = await db.TemporaryHolds.AsNoTracking().AnyAsync(item =>
                item.TenantId == tenantId && item.EmployeeId == employeeId && item.ExpiresAtUtc > now &&
                current < item.EndsAtUtc && end > item.StartsAtUtc, cancellationToken);

            if (current >= now && !overlapsBooking && !overlapsBreak && !overlapsBlock && !hasHold)
                result.Add(new AvailableSlotResponse(current, end, new DurationResponse(durationMinutes)));

            current = current.AddMinutes(15);
        }

        return OperationResult<IList<AvailableSlotResponse>>.Success(result);
    }
}
