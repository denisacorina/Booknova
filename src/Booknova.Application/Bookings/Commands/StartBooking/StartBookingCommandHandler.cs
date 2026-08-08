using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Bookings.Commands.StartBooking;

public sealed class StartBookingCommandHandler(
    IBookingRepository bookingRepository,
    IBookingHubNotifier hubNotifier,
    ICurrentTenantService currentTenant,
    IUnitOfWork unitOfWork)
    : IRequestHandler<StartBookingCommand, Result>
{
    public async Task<Result> Handle(StartBookingCommand request, CancellationToken ct)
    {
        var booking = await bookingRepository.GetByIdAsync(request.BookingId, ct);
        if (booking is null) return Result.NotFound("Booking not found");

        try
        {
            booking.Start();
        }
        catch (InvalidOperationException ex)
        {
            return Result.Conflict(ex.Message);
        }

        bookingRepository.Update(booking);
        await unitOfWork.SaveChangesAsync(ct);

        var tenantId = currentTenant.GetTenantIdOrThrow();
        await hubNotifier.BookingStatusChangedAsync(tenantId, booking.Id, "InProgress", ct);

        return Result.Success();
    }
}
