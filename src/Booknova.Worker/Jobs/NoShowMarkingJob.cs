using Booknova.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;

namespace Booknova.Worker.Jobs;

public class NoShowMarkingJob(
    IBookingJobRepository bookings,
    IClientRepository clients,
    IUnitOfWork uow,
    ILogger<NoShowMarkingJob> logger)
{
    // Runs every 15 minutes — marks confirmed bookings that ended > 30 min ago as NoShow
    public async Task RunAsync(CancellationToken ct = default)
    {
        var cutoff = DateTime.UtcNow.AddMinutes(-30);
        var expired = await bookings.GetExpiredConfirmedAsync(cutoff, ct);

        foreach (var booking in expired)
        {
            booking.MarkNoShow();
            var client = await clients.GetByIdAsync(booking.ClientId, ct);
            if (client is null)
            {
                logger.LogWarning(
                    "AUTO NO-SHOW — BookingId: {Id} marked no-show but client {ClientId} was not found",
                    booking.Id,
                    booking.ClientId);
            }
            else
            {
                client.RecordNoShow();
            }
            logger.LogInformation(
                "AUTO NO-SHOW — BookingId: {Id}, Employee: {EmployeeId}, EndedAt: {End:g}",
                booking.Id, booking.EmployeeId, booking.TimeSlot.End);
        }

        if (expired.Count > 0)
        {
            await uow.SaveChangesAsync(ct);
            logger.LogInformation("Marked {Count} booking(s) as NoShow", expired.Count);
        }
    }
}
