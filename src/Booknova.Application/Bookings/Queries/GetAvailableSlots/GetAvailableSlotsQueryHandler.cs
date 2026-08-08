using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Bookings.ValueObjects;
using MediatR;

namespace Booknova.Application.Bookings.Queries.GetAvailableSlots;

public sealed class GetAvailableSlotsQueryHandler(
    IBookingRepository bookingRepository,
    IEmployeeRepository employeeRepository,
    IBlockedSlotRepository blockedSlotRepository,
    IRepository<Domain.Services.Service> serviceRepository)
    : IRequestHandler<GetAvailableSlotsQuery, Result<IList<TimeSlot>>>
{
    public async Task<Result<IList<TimeSlot>>> Handle(GetAvailableSlotsQuery request, CancellationToken ct)
    {
        var employee = await employeeRepository.GetWithScheduleAsync(request.EmployeeId, ct);
        if (employee is null) return Result.NotFound("Employee not found");
        if (!employee.IsAvailableOn(request.Date)) return Result.Success<IList<TimeSlot>>([]);

        var serviceIds = request.ServiceIds is { Count: > 0 }
            ? request.ServiceIds.Distinct().ToList()
            : request.ServiceId.HasValue ? [request.ServiceId.Value] : [];

        if (serviceIds.Count == 0) return Result.Invalid(new ValidationError("At least one service is required"));

        var serviceDuration = TimeSpan.Zero;
        foreach (var serviceId in serviceIds)
        {
            var service = await serviceRepository.GetByIdAsync(serviceId, ct);
            if (service is null) return Result.NotFound("Service not found");
            if (!service.IsActive) return Result.Success<IList<TimeSlot>>([]);
            serviceDuration += service.TotalDuration.ToTimeSpan();
        }

        var dayOfWeek = request.Date.DayOfWeek;
        var schedule = employee.Schedules.FirstOrDefault(s =>
            s.Day == dayOfWeek &&
            (!request.LocationId.HasValue || s.LocationId == request.LocationId.Value))
            ?? employee.Schedules.FirstOrDefault(s => s.Day == dayOfWeek); // fallback: any schedule that day
        if (schedule is null) return Result.Success<IList<TimeSlot>>([]);

        var existingBookings = await bookingRepository.GetByEmployeeAndDateAsync(request.EmployeeId, request.Date, ct);
        var blockedSlots = await blockedSlotRepository.GetBySalonAndDateAsync(employee.SalonId, request.Date, ct);
        var relevantBlockedSlots = blockedSlots.Where(b => b.EmployeeId is null || b.EmployeeId == request.EmployeeId).ToList();
        var slots = new List<TimeSlot>();

        var now = DateTime.UtcNow;
        var current = request.Date.ToDateTime(schedule.StartsAt, DateTimeKind.Utc);
        var end = request.Date.ToDateTime(schedule.EndsAt, DateTimeKind.Utc);

        while (current.Add(serviceDuration) <= end)
        {
            // Skip slots that are already in the past
            if (current < now) { current = current.AddMinutes(15); continue; }

            var slotEnd = current.Add(serviceDuration);
            var candidate = new TimeSlot(current, slotEnd);

            var isBlocked = existingBookings.Any(b =>
                b.TimeSlot.Overlaps(candidate));

            var isDuringBreak = schedule.Breaks.Any(br =>
                current < request.Date.ToDateTime(br.EndsAt, DateTimeKind.Utc) &&
                slotEnd > request.Date.ToDateTime(br.StartsAt, DateTimeKind.Utc));

            var isBlockedByCalendar = relevantBlockedSlots.Any(bs =>
                bs.TimeSlot.Overlaps(candidate));

            if (!isBlocked && !isDuringBreak && !isBlockedByCalendar)
                slots.Add(candidate);

            current = current.AddMinutes(15); // 15-minute slot grid
        }

        return Result.Success<IList<TimeSlot>>(slots);
    }
}
