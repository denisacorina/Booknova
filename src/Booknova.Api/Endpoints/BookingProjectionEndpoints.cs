using Booknova.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Booknova.Api.Endpoints;

public static class BookingProjectionEndpoints
{
    public static WebApplication MapBookingProjectionEndpoints(this WebApplication app)
    {
        app.MapGet("/internal/booking-projections", async (
            HttpContext context,
            AppDbContext db,
            IConfiguration configuration,
            CancellationToken cancellationToken) =>
        {
            var expectedKey = configuration["InternalApi:Key"];
            var suppliedKey = context.Request.Headers["X-Booknova-Internal-Key"].FirstOrDefault();
            if (string.IsNullOrWhiteSpace(expectedKey) || !string.Equals(expectedKey, suppliedKey, StringComparison.Ordinal))
                return Results.Unauthorized();

            var clients = await db.Clients.IgnoreQueryFilters().AsNoTracking().ToListAsync(cancellationToken);
            var salons = await db.Salons.IgnoreQueryFilters().AsNoTracking().ToListAsync(cancellationToken);
            var employees = await db.Employees.IgnoreQueryFilters().AsNoTracking().ToListAsync(cancellationToken);
            var schedules = await db.EmployeeSchedules.IgnoreQueryFilters().AsNoTracking().ToListAsync(cancellationToken);
            var breaks = await db.Breaks.IgnoreQueryFilters().AsNoTracking().ToListAsync(cancellationToken);
            var services = await db.Services.IgnoreQueryFilters().AsNoTracking().ToListAsync(cancellationToken);
            var offers = await db.EmployeeServiceOffers.IgnoreQueryFilters().AsNoTracking().ToListAsync(cancellationToken);
            var promotions = await db.EmployeeServicePromotions.IgnoreQueryFilters().AsNoTracking().ToListAsync(cancellationToken);
            var blockedSlots = await db.BlockedSlots.IgnoreQueryFilters().AsNoTracking().ToListAsync(cancellationToken);
            var packages = await db.ClientPackages.IgnoreQueryFilters().AsNoTracking().ToListAsync(cancellationToken);
            var freezes = await db.PackageFreezePeriods.IgnoreQueryFilters().AsNoTracking().ToListAsync(cancellationToken);
            var tenantIds = salons.Select(item => item.TenantId)
                .Concat(clients.Select(item => item.TenantId))
                .Distinct()
                .ToArray();

            var snapshots = tenantIds.Select(tenantId => new
            {
                tenantId,
                clients = clients.Where(item => item.TenantId == tenantId).Select(item => new
                {
                    item.Id,
                    item.TenantId,
                    item.FullName,
                    email = item.Email == null ? null : item.Email.Value,
                    item.IsBlacklisted,
                    item.BlacklistReason,
                    item.NoShowCount
                }),
                salons = salons.Where(item => item.TenantId == tenantId).Select(item => new
                {
                    item.Id,
                    item.TenantId,
                    item.Name,
                    item.RequiresAdvancePayment,
                    item.AdvancePaymentAmount
                }),
                employees = employees.Where(item => item.TenantId == tenantId).Select(item => new
                {
                    item.Id,
                    item.TenantId,
                    item.SalonId,
                    item.UserId,
                    item.FullName,
                    item.IsActive,
                    item.RequiresAdvancePaymentOverride,
                    item.AdvancePaymentAmount
                }),
                employeeSchedules = schedules.Where(item => item.TenantId == tenantId).Select(item => new
                {
                    item.Id,
                    item.TenantId,
                    item.EmployeeId,
                    item.LocationId,
                    item.Day,
                    item.StartsAt,
                    item.EndsAt
                }),
                employeeBreaks = breaks.Where(item => item.TenantId == tenantId).Select(item => new
                {
                    item.Id,
                    item.TenantId,
                    item.ScheduleId,
                    item.StartsAt,
                    item.EndsAt
                }),
                services = services.Where(item => item.TenantId == tenantId).Select(item => new
                {
                    item.Id,
                    item.TenantId,
                    item.SalonId,
                    item.Name,
                    priceAmount = item.Price.Amount,
                    currency = item.Price.Currency,
                    durationMinutes = item.Duration.Minutes,
                    bufferMinutes = item.BufferTime.Minutes,
                    item.IsActive
                }),
                employeeServiceOffers = offers.Where(item => item.TenantId == tenantId).Select(item => new
                {
                    item.Id,
                    item.TenantId,
                    item.SalonId,
                    item.EmployeeId,
                    item.ServiceId,
                    item.BasePrice,
                    item.EffectivePrice,
                    item.DurationMinutes,
                    item.Active
                }),
                promotions = promotions.Where(item => item.TenantId == tenantId).Select(item => new
                {
                    item.Id,
                    item.TenantId,
                    item.EmployeeId,
                    item.ServiceId,
                    item.DiscountPercent,
                    startsAtUtc = item.StartsAt,
                    endsAtUtc = item.EndsAt,
                    item.IsActive
                }),
                blockedSlots = blockedSlots.Where(item => item.TenantId == tenantId).Select(item => new
                {
                    item.Id,
                    item.TenantId,
                    item.SalonId,
                    item.EmployeeId,
                    startsAtUtc = item.TimeSlot.Start,
                    endsAtUtc = item.TimeSlot.End
                }),
                clientPackages = packages.Where(item => item.TenantId == tenantId).Select(item => new
                {
                    item.Id,
                    item.TenantId,
                    item.ClientId,
                    item.SalonId,
                    item.ServiceId,
                    item.TotalSessions,
                    item.ReservedSessions,
                    item.ConsumedSessions,
                    item.ValidFrom,
                    item.ValidUntil,
                    item.IsActive
                }),
                packageFreezes = freezes.Where(item => item.TenantId == tenantId).Select(item => new
                {
                    item.Id,
                    item.TenantId,
                    packageId = item.ClientPackageId,
                    item.StartsOn,
                    item.EndsOn,
                    item.DayCount
                })
            });

            return Results.Ok(snapshots);
        }).AllowAnonymous();

        return app;
    }
}
