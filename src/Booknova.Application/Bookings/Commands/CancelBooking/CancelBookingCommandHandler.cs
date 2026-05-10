using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Bookings.Commands.CancelBooking;

public sealed class CancelBookingCommandHandler(
    IBookingRepository bookingRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CancelBookingCommand, Result>
{
    public async Task<Result> Handle(CancelBookingCommand request, CancellationToken ct)
    {
        var booking = await bookingRepository.GetByIdAsync(request.BookingId, ct);
        if (booking is null) return Result.NotFound("Booking not found");

        try
        {
            booking.Cancel(request.Reason);
        }
        catch (InvalidOperationException ex)
        {
            return Result.Error(ex.Message);
        }

        bookingRepository.Update(booking);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}
