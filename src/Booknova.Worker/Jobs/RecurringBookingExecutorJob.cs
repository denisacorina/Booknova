using Booknova.Application.Bookings.Commands.CreateBooking;
using Booknova.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Booknova.Worker.Jobs;

public class RecurringBookingExecutorJob(
    AppDbContext db,
    ISender sender,
    ILogger<RecurringBookingExecutorJob> logger)
{
    // Runs daily at 01:00 UTC — creates bookings for recurring templates due in the next 7 days
    public async Task RunAsync(CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var horizon = today.AddDays(7);

        var templates = await db.RecurringBookingTemplates
            .IgnoreQueryFilters()
            .Where(t => t.Occurrences > 0)
            .ToListAsync(ct);

        if (templates.Count == 0)
        {
            logger.LogDebug("RecurringBookingExecutor: no active templates found");
            return;
        }

        logger.LogInformation("RecurringBookingExecutor: processing {Count} template(s)", templates.Count);

        var created = 0;
        var failed  = 0;

        foreach (var template in templates)
        {
            // Find the next occurrence of the template's day-of-week within the horizon
            var candidate = today;
            while (candidate <= horizon)
            {
                if (candidate.DayOfWeek == template.DayOfWeek) break;
                candidate = candidate.AddDays(1);
            }

            if (candidate > horizon)
                continue;

            var startsAt = candidate.ToDateTime(template.StartTime, DateTimeKind.Utc);
            var endsAt   = startsAt.AddMinutes(template.DurationMinutes);

            // Check whether a booking for this template+date already exists to prevent duplicates
            var alreadyExists = await db.Bookings
                .IgnoreQueryFilters()
                .AnyAsync(b =>
                    b.EmployeeId == template.EmployeeId &&
                    b.ClientId   == template.ClientId   &&
                    b.TimeSlot.Start == startsAt, ct);

            if (alreadyExists)
                continue;

            var mainLocation = await db.Set<Booknova.Domain.Salons.SalonLocation>()
                .IgnoreQueryFilters()
                .Where(l => l.SalonId == template.SalonId)
                .OrderBy(l => !l.IsMainLocation)
                .Select(l => l.Id)
                .FirstOrDefaultAsync(ct);

            if (mainLocation == Guid.Empty)
            {
                failed++;
                logger.LogWarning("RecurringBookingExecutor: no location found for salon {SalonId}", template.SalonId);
                continue;
            }

            var command = new CreateBookingCommand(
                SalonId:    template.SalonId,
                LocationId: mainLocation,
                EmployeeId: template.EmployeeId,
                ClientId:   template.ClientId,
                ServiceId:  null,
                ServiceIds: [template.ServiceId],
                StartsAt:   startsAt,
                Notes:      "Recurring appointment",
                Source:     "EmployeeDirect");

            try
            {
                var result = await sender.Send(command, ct);
                if (result.IsSuccess)
                {
                    template.DecrementOccurrence();
                    created++;
                    logger.LogInformation(
                        "RecurringBookingExecutor: created booking for template {TemplateId} on {Date}",
                        template.Id, candidate);
                }
                else
                {
                    failed++;
                    logger.LogWarning(
                        "RecurringBookingExecutor: could not create booking for template {TemplateId} on {Date}: {Errors}",
                        template.Id, candidate, string.Join(", ", result.Errors));
                }
            }
            catch (Exception ex)
            {
                failed++;
                logger.LogError(ex,
                    "RecurringBookingExecutor: exception creating booking for template {TemplateId}", template.Id);
            }
        }

        await db.SaveChangesAsync(ct);
        logger.LogInformation(
            "RecurringBookingExecutor: run complete — {Created} created, {Failed} failed",
            created, failed);
    }
}
