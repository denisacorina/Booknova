using Booknova.BookingService.Persistence;
using Booknova.BookingService.Integration;
using Microsoft.EntityFrameworkCore;

namespace Booknova.BookingService.Endpoints;

public sealed record ProjectionSnapshot(
    Guid TenantId,
    IList<ClientProjection> Clients,
    IList<SalonProjection> Salons,
    IList<EmployeeProjection> Employees,
    IList<EmployeeScheduleProjection> EmployeeSchedules,
    IList<EmployeeBreakProjection> EmployeeBreaks,
    IList<ServiceProjection> Services,
    IList<EmployeeServiceOfferProjection> EmployeeServiceOffers,
    IList<PromotionProjection> Promotions,
    IList<BlockedSlotProjection> BlockedSlots,
    IList<ClientPackageProjection> ClientPackages,
    IList<PackageFreezeProjection> PackageFreezes);

public static class ProjectionEndpoints
{
    public static IEndpointRouteBuilder MapProjectionEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/internal/projections/status", async (
            HttpContext context,
            BookingDbContext db,
            IConfiguration configuration,
            CancellationToken cancellationToken) =>
        {
            var expectedKey = configuration["InternalApi:Key"];
            var suppliedKey = context.Request.Headers["X-Booknova-Internal-Key"].FirstOrDefault();
            if (string.IsNullOrWhiteSpace(expectedKey) || !string.Equals(expectedKey, suppliedKey, StringComparison.Ordinal))
                return Results.Unauthorized();
            return Results.Ok(new
            {
                clients = await db.Clients.CountAsync(cancellationToken),
                salons = await db.Salons.CountAsync(cancellationToken),
                employees = await db.Employees.CountAsync(cancellationToken),
                services = await db.Services.CountAsync(cancellationToken),
                offers = await db.EmployeeServiceOffers.CountAsync(cancellationToken),
                pendingOutboxMessages = await db.OutboxMessages.CountAsync(item => item.PublishedAtUtc == null, cancellationToken)
            });
        }).AllowAnonymous();

        endpoints.MapPut("/internal/projections/snapshot", async (
            HttpContext context,
            ProjectionSnapshot snapshot,
            ProjectionSnapshotImporter importer,
            IConfiguration configuration,
            CancellationToken cancellationToken) =>
        {
            var expectedKey = configuration["InternalApi:Key"];
            var suppliedKey = context.Request.Headers["X-Booknova-Internal-Key"].FirstOrDefault();
            if (string.IsNullOrWhiteSpace(expectedKey) || !string.Equals(expectedKey, suppliedKey, StringComparison.Ordinal))
                return Results.Unauthorized();
            try { await importer.ImportAsync(snapshot, cancellationToken); }
            catch (InvalidOperationException exception)
            {
                return Results.Problem(statusCode: 400, title: "Invalid projection snapshot", detail: exception.Message);
            }
            return Results.NoContent();
        }).AllowAnonymous();

        return endpoints;
    }
}
