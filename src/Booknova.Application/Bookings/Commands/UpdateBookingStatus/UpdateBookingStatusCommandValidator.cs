using FluentValidation;

namespace Booknova.Application.Bookings.Commands.UpdateBookingStatus;

public sealed class UpdateBookingStatusCommandValidator : AbstractValidator<UpdateBookingStatusCommand>
{
    private static readonly string[] AllowedStatuses = ["Confirmed", "Completed", "NoShow"];

    public UpdateBookingStatusCommandValidator()
    {
        RuleFor(x => x.BookingId).NotEmpty();
        RuleFor(x => x.Status)
            .NotEmpty()
            .Must(status => AllowedStatuses.Contains(status, StringComparer.OrdinalIgnoreCase))
            .WithMessage("Status must be Confirmed, Completed, or NoShow.");
    }
}
