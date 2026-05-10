using FluentValidation;

namespace Booknova.Application.Bookings.Commands.RescheduleBooking;

public sealed class RescheduleBookingCommandValidator : AbstractValidator<RescheduleBookingCommand>
{
    public RescheduleBookingCommandValidator()
    {
        RuleFor(x => x.BookingId).NotEmpty();
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.StartsAt)
            .GreaterThan(DateTime.UtcNow)
            .WithMessage("Booking must be rescheduled to a future time.");
        RuleFor(x => x.EndsAt)
            .GreaterThan(x => x.StartsAt)
            .WithMessage("End time must be after start time.");
    }
}
