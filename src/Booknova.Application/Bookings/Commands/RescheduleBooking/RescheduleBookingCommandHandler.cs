using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Bookings.ValueObjects;
using MediatR;

namespace Booknova.Application.Bookings.Commands.RescheduleBooking;

public sealed class RescheduleBookingCommandHandler(
    IBookingRepository bookingRepository,
    IEmployeeRepository employeeRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<RescheduleBookingCommand, Result>
{
    public async Task<Result> Handle(RescheduleBookingCommand request, CancellationToken ct)
    {
        var booking = await bookingRepository.GetByIdAsync(request.BookingId, ct);
        if (booking is null)
            return Result.NotFound("Booking not found");

        var employee = await employeeRepository.GetByIdAsync(request.EmployeeId, ct);
        if (employee is null)
            return Result.NotFound("Employee not found");

        if (employee.SalonId != booking.SalonId)
            return Result.Invalid(new ValidationError("Employee must belong to the booking salon"));

        var newTimeSlot = new TimeSlot(request.StartsAt, request.EndsAt);
        var newDate = DateOnly.FromDateTime(newTimeSlot.Start);
        if (!employee.IsAvailableOn(newDate))
            return Result.Conflict("Employee is not available on the selected date");

        var schedule = employee.Schedules.FirstOrDefault(s => s.Day == newDate.DayOfWeek);
        if (schedule is null)
            return Result.Conflict("Employee does not work on the selected date");

        var startTime = TimeOnly.FromDateTime(newTimeSlot.Start);
        var endTime = TimeOnly.FromDateTime(newTimeSlot.End);
        if (startTime < schedule.StartsAt || endTime > schedule.EndsAt)
            return Result.Conflict("Selected time is outside employee working hours");

        var isDuringBreak = schedule.Breaks.Any(breakTime =>
            startTime < breakTime.EndsAt && endTime > breakTime.StartsAt);
        if (isDuringBreak)
            return Result.Conflict("Selected time overlaps an employee break");

        var hasOverlap = await bookingRepository.HasOverlapAsync(
            request.EmployeeId,
            newTimeSlot,
            request.BookingId,
            ct);

        if (hasOverlap)
            return Result.Conflict("The selected time slot is no longer available");

        try
        {
            booking.Reschedule(newTimeSlot, request.EmployeeId);
        }
        catch (InvalidOperationException ex)
        {
            return Result.Conflict(ex.Message);
        }

        bookingRepository.Update(booking);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}
