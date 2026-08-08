using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Bookings.Enums;
using Booknova.Domain.Reviews;
using Booknova.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Booknova.Api.Endpoints;

public static class ReviewEndpoints
{
    public static WebApplication MapReviewEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/reviews").WithTags("Reviews").RequireAuthorization();

        group.MapGet("/salon/{salonId:guid}", async (Guid salonId, AppDbContext db, CancellationToken ct) =>
        {
            var items = await db.Reviews.AsNoTracking().Where(x => x.SalonId == salonId && !x.IsHidden).ToListAsync(ct);
            return Results.Ok(items);
        });

        group.MapPost("/", async (
            CreateReviewRequest request,
            ICurrentTenantService tenant,
            ICurrentUserService currentUser,
            IClientRepository clientRepository,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var booking = await db.Bookings.AsNoTracking().FirstOrDefaultAsync(x => x.Id == request.BookingId, ct);
            if (booking is null) return Results.NotFound("Booking not found");
            if (booking.Status != BookingStatus.Completed || booking.TimeSlot.End > DateTime.UtcNow)
                return Results.BadRequest("Review is allowed only for completed appointments.");

            var email = currentUser.Email;
            if (string.IsNullOrWhiteSpace(email))
                return Results.Unauthorized();

            var client = await clientRepository.GetByEmailAsync(email, ct);
            if (client is null || client.Id != booking.ClientId)
                return Results.Forbid();

            var exists = await db.Reviews.AnyAsync(x => x.BookingId == booking.Id, ct);
            if (exists) return Results.Conflict("A review for this booking already exists.");

            var review = new Review(tenant.GetTenantIdOrThrow(), booking.Id, booking.SalonId, booking.EmployeeId, booking.ClientId, request.Rating, request.Comment, true);
            db.Reviews.Add(review);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/reviews/{review.Id}", new { review.Id, review.IsVerified });
        });

        group.MapPost("/{id:guid}/moderate", async (Guid id, ModerateReviewRequest request, AppDbContext db, CancellationToken ct) =>
        {
            var review = await db.Reviews.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (review is null) return Results.NotFound();
            review.Moderate(request.Hide);
            await db.SaveChangesAsync(ct);
            return Results.Ok();
        }).RequireAuthorization("AdminPolicy");

        return app;
    }

    public sealed record CreateReviewRequest(Guid BookingId, int Rating, string Comment);
    public sealed record ModerateReviewRequest(bool Hide);
}
