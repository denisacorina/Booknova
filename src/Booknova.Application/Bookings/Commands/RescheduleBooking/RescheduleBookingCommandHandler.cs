using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Bookings.ValueObjects;
using Booknova.Domain.Shared.ValueObjects;
using MediatR;

namespace Booknova.Application.Bookings.Commands.RescheduleBooking;

public sealed class RescheduleBookingCommandHandler(
    IBookingRepository bookingRepository,
    IEmployeeRepository employeeRepository,
    IClientPackageRepository clientPackageRepository,
    IEmployeePromotionRepository promotionRepository,
    IRepository<Domain.Services.Service> serviceRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<RescheduleBookingCommand, Result>
{
    public async Task<Result> Handle(RescheduleBookingCommand request, CancellationToken ct)
    {
        var booking = await bookingRepository.GetByIdAsync(request.BookingId, ct);
        if (booking is null)
            return Result.NotFound("Booking not found");

        var employee = await employeeRepository.GetWithScheduleAsync(request.EmployeeId, ct);
        if (employee is null)
            return Result.NotFound("Employee not found");

        if (employee.SalonId != booking.SalonId)
            return Result.Invalid(new ValidationError("Employee must belong to the booking salon"));

        var newTimeSlot = new TimeSlot(request.StartsAt, request.EndsAt);
        var newDate = DateOnly.FromDateTime(newTimeSlot.Start);

        if (booking.ClientPackageId.HasValue)
        {
            var package = await clientPackageRepository.GetWithDetailsAsync(booking.ClientPackageId.Value, ct);
            if (package is null)
                return Result.NotFound("Package linked to booking was not found");
            if (!package.IsUsableOn(newDate))
                return Result.Conflict("Package is not usable on the selected reschedule date");
        }

        if (!employee.IsAvailableOn(newDate))
            return Result.Conflict("Employee is not available on the selected date");

        var schedule = employee.Schedules.FirstOrDefault(s => s.Day == newDate.DayOfWeek);
        if (schedule is null)
            return Result.Conflict("Employee does not work on the selected date");

        var startTime = TimeOnly.FromDateTime(newTimeSlot.Start);
        var endTime = TimeOnly.FromDateTime(newTimeSlot.End);
        if (startTime < schedule.StartsAt || endTime > schedule.EndsAt)
            return Result.Conflict("Selected time is outside employee working hours");

        var isDuringBreak = schedule.Breaks.Any(b =>
            startTime < b.EndsAt && endTime > b.StartsAt);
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

        // Reprice slots for the new date — promotions may have changed
        var promotions = await promotionRepository.GetByEmployeeAsync(request.EmployeeId, ct);
        var newStartUtc = request.StartsAt.Kind == DateTimeKind.Utc
            ? request.StartsAt
            : DateTime.SpecifyKind(request.StartsAt, DateTimeKind.Utc);

        var priceUpdates = new Dictionary<Guid, Money>();
        foreach (var slot in booking.Slots)
        {
            var service = await serviceRepository.GetByIdAsync(slot.ServiceId, ct);
            if (service is null) continue;

            var bestDiscount = promotions
                .Where(p => p.AppliesTo(request.EmployeeId, slot.ServiceId, newStartUtc))
                .OrderByDescending(p => p.DiscountPercent)
                .Select(p => p.DiscountPercent)
                .FirstOrDefault();

            var newPrice = bestDiscount > 0
                ? new Money(Math.Round(service.Price.Amount * (1m - bestDiscount / 100m), 2, MidpointRounding.AwayFromZero), service.Price.Currency)
                : service.Price;

            priceUpdates[slot.ServiceId] = newPrice;
        }

        if (priceUpdates.Count > 0)
            booking.UpdatePrices(priceUpdates);

        bookingRepository.Update(booking);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}
