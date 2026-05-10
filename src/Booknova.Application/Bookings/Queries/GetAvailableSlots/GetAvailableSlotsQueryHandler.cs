using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Bookings.ValueObjects;
using MediatR;

namespace Booknova.Application.Bookings.Queries.GetAvailableSlots;

public sealed class GetAvailableSlotsQueryHandler(
    IBookingRepository bookingRepository,
    ITemporaryHoldRepository holdRepository,
    IEmployeeRepository employeeRepository,
    IRepository<Domain.Services.Service> serviceRepository)
    : IRequestHandler<GetAvailableSlotsQuery, Result<IList<TimeSlot>>>
{
    public async Task<Result<IList<TimeSlot>>> Handle(GetAvailableSlotsQuery request, CancellationToken ct)
    {
        var employee = await employeeRepository.GetByIdAsync(request.EmployeeId, ct);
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
        var schedule = employee.Schedules.FirstOrDefault(s => s.Day == dayOfWeek);
        if (schedule is null) return Result.Success<IList<TimeSlot>>([]);

        var existingBookings = await bookingRepository.GetByEmployeeAndDateAsync(request.EmployeeId, request.Date, ct);
        var activeHolds = await holdRepository.GetActiveByEmployeeAndDateAsync(request.EmployeeId, request.Date, ct);
        var slots = new List<TimeSlot>();

        var current = request.Date.ToDateTime(schedule.StartsAt);
        var end = request.Date.ToDateTime(schedule.EndsAt);

        while (current.Add(serviceDuration) <= end)
        {
            var slotEnd = current.Add(serviceDuration);
            var candidate = new TimeSlot(current, slotEnd);

            var isBlocked = existingBookings.Any(b =>
                b.TimeSlot.Overlaps(candidate))
                || activeHolds.Any(h => h.TimeSlot.Overlaps(candidate));

            var isDuringBreak = schedule.Breaks.Any(br =>
                current < request.Date.ToDateTime(br.EndsAt) &&
                slotEnd > request.Date.ToDateTime(br.StartsAt));

            if (!isBlocked && !isDuringBreak)
                slots.Add(candidate);

            current = current.AddMinutes(15); // 15-minute slot grid
        }

        return Result.Success<IList<TimeSlot>>(slots);
    }
}
