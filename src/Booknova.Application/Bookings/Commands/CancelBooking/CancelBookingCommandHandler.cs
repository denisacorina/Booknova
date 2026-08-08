using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Bookings.Commands.CancelBooking;

public sealed class CancelBookingCommandHandler(
    IBookingRepository bookingRepository,
    IClientPackageRepository clientPackageRepository,
    IBookingHubNotifier hubNotifier,
    ICurrentTenantService currentTenant,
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
        if (booking.ClientPackageId.HasValue)
        {
            var package = await clientPackageRepository.GetWithDetailsAsync(booking.ClientPackageId.Value, ct);
            if (package is not null)
            {
                package.ReleaseReservation(booking.Id);
                clientPackageRepository.Update(package);
            }
        }
        await unitOfWork.SaveChangesAsync(ct);

        var tenantId = currentTenant.GetTenantIdOrThrow();
        await hubNotifier.QueueUpdatedAsync(tenantId, booking.SalonId, ct);

        return Result.Success();
    }
}
