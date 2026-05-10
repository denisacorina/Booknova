using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Booknova.Application.Bookings.Commands.UpdateBookingStatus;

public sealed class UpdateBookingStatusCommandHandler(
    IBookingRepository bookingRepository,
    IClientRepository clientRepository,
    ILogger<UpdateBookingStatusCommandHandler> logger,
    IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateBookingStatusCommand, Result>
{
    public async Task<Result> Handle(UpdateBookingStatusCommand request, CancellationToken ct)
    {
        var booking = await bookingRepository.GetByIdAsync(request.BookingId, ct);
        if (booking is null)
            return Result.NotFound("Booking not found");

        try
        {
            switch (request.Status.Trim().ToLowerInvariant())
            {
                case "confirmed":
                    booking.Confirm();
                    break;
                case "completed":
                    booking.Complete();
                    break;
                case "noshow":
                    booking.MarkNoShow();
                    var client = await clientRepository.GetByIdAsync(booking.ClientId, ct);
                    if (client is null)
                        logger.LogWarning("Could not record no-show count because client {ClientId} was not found", booking.ClientId);
                    else
                        client.RecordNoShow();
                    break;
                default:
                    return Result.Invalid(new ValidationError("Status must be Confirmed, Completed, or NoShow."));
            }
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
