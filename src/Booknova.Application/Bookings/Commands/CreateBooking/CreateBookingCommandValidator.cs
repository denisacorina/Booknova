using FluentValidation;

namespace Booknova.Application.Bookings.Commands.CreateBooking;

public sealed class CreateBookingCommandValidator : AbstractValidator<CreateBookingCommand>
{
    public CreateBookingCommandValidator()
    {
        RuleFor(x => x.SalonId).NotEmpty();
        RuleFor(x => x.LocationId).NotEmpty();
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.ClientId).NotEmpty();
        RuleFor(x => x)
            .Must(x => x.ServiceId.HasValue || x.ServiceIds is { Count: > 0 })
            .WithMessage("At least one service is required.");
        RuleFor(x => x.StartsAt)
            .Must(dt => dt.ToUniversalTime() > DateTime.UtcNow)
            .WithMessage("Booking must be in the future");
        RuleFor(x => x.Notes).MaximumLength(1000).When(x => x.Notes is not null);
    }
}
