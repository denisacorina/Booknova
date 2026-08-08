using Booknova.Domain.Bookings.Enums;
using Booknova.Domain.Marketplace;
using Booknova.Application.Common.Interfaces;
using Booknova.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Booknova.Api.Endpoints;

public static class MarketplaceEndpoints
{
    public static WebApplication MapMarketplaceEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/marketplace").WithTags("Marketplace").RequireAuthorization();

        group.MapGet("/discovery", async (Guid? salonId, string? q, AppDbContext db, CancellationToken ct) =>
        {
            var query = db.Salons.AsNoTracking().AsQueryable();
            if (salonId.HasValue) query = query.Where(x => x.Id == salonId.Value);
            if (!string.IsNullOrWhiteSpace(q)) query = query.Where(x => x.Name.ToLower().Contains(q.ToLower()));

            var list = await query
                .Select(x => new
                {
                    x.Id,
                    x.Name,
                    Score = 100m
                        - db.Bookings.Count(b => b.SalonId == x.Id && b.Status == BookingStatus.Cancelled)
                        + db.Bookings.Count(b => b.SalonId == x.Id && b.Status == BookingStatus.Completed)
                })
                .OrderByDescending(x => x.Score)
                .Take(50)
                .ToListAsync(ct);

            return Results.Ok(list);
        });

        group.MapGet("/last-minute-slots", async (Guid salonId, DateTime fromUtc, DateTime toUtc, AppDbContext db, CancellationToken ct) =>
        {
            var bookedEmployeeIds = await db.Bookings
                .Where(x => x.SalonId == salonId && x.TimeSlot.Start < toUtc && x.TimeSlot.End > fromUtc)
                .Select(x => x.EmployeeId)
                .Distinct()
                .ToListAsync(ct);

            var availableEmployees = await db.Employees
                .Where(x => x.SalonId == salonId && x.IsActive && !bookedEmployeeIds.Contains(x.Id))
                .Select(x => new { x.Id, x.FirstName, x.LastName })
                .ToListAsync(ct);

            return Results.Ok(availableEmployees);
        });

        group.MapGet("/promotions", async (AppDbContext db, CancellationToken ct) =>
        {
            var now = DateTime.UtcNow;
            var items = await db.MarketplacePromotions.AsNoTracking()
                .Where(x => x.IsPublished && x.StartsAt <= now && x.EndsAt >= now)
                .OrderBy(x => x.EndsAt)
                .ToListAsync(ct);
            return Results.Ok(items);
        });

        group.MapPost("/promotions", async (CreatePromotionRequest request, ICurrentTenantService tenant, AppDbContext db, CancellationToken ct) =>
        {
            var promo = new MarketplacePromotion(tenant.GetTenantIdOrThrow(), request.SalonId, request.ServiceId, request.Title, request.DiscountPercent, request.StartsAt, request.EndsAt);
            db.MarketplacePromotions.Add(promo);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/marketplace/promotions/{promo.Id}", new { promo.Id });
        });

        return app;
    }

    public sealed record CreatePromotionRequest(Guid SalonId, Guid? ServiceId, string Title, decimal DiscountPercent, DateTime StartsAt, DateTime EndsAt);
}
