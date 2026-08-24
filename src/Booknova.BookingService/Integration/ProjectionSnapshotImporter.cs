using Booknova.BookingService.Endpoints;
using Booknova.BookingService.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Booknova.BookingService.Integration;

public sealed class ProjectionSnapshotImporter(BookingDbContext db)
{
    public async Task ImportAsync(ProjectionSnapshot snapshot, CancellationToken cancellationToken)
    {
        if (snapshot.TenantId == Guid.Empty || !AllBelongToTenant(snapshot))
            throw new InvalidOperationException("Every projection row must belong to the snapshot tenant.");

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Clients.Where(item => item.TenantId == snapshot.TenantId).ExecuteDeleteAsync(cancellationToken);
        await db.Salons.Where(item => item.TenantId == snapshot.TenantId).ExecuteDeleteAsync(cancellationToken);
        await db.EmployeeBreaks.Where(item => item.TenantId == snapshot.TenantId).ExecuteDeleteAsync(cancellationToken);
        await db.EmployeeSchedules.Where(item => item.TenantId == snapshot.TenantId).ExecuteDeleteAsync(cancellationToken);
        await db.Employees.Where(item => item.TenantId == snapshot.TenantId).ExecuteDeleteAsync(cancellationToken);
        await db.Services.Where(item => item.TenantId == snapshot.TenantId).ExecuteDeleteAsync(cancellationToken);
        await db.EmployeeServiceOffers.Where(item => item.TenantId == snapshot.TenantId).ExecuteDeleteAsync(cancellationToken);
        await db.Promotions.Where(item => item.TenantId == snapshot.TenantId).ExecuteDeleteAsync(cancellationToken);
        await db.BlockedSlots.Where(item => item.TenantId == snapshot.TenantId).ExecuteDeleteAsync(cancellationToken);
        await db.PackageFreezes.Where(item => item.TenantId == snapshot.TenantId).ExecuteDeleteAsync(cancellationToken);
        await db.ClientPackages.Where(item => item.TenantId == snapshot.TenantId).ExecuteDeleteAsync(cancellationToken);

        db.Clients.AddRange(snapshot.Clients);
        db.Salons.AddRange(snapshot.Salons);
        db.Employees.AddRange(snapshot.Employees);
        db.EmployeeSchedules.AddRange(snapshot.EmployeeSchedules);
        db.EmployeeBreaks.AddRange(snapshot.EmployeeBreaks);
        db.Services.AddRange(snapshot.Services);
        db.EmployeeServiceOffers.AddRange(snapshot.EmployeeServiceOffers);
        db.Promotions.AddRange(snapshot.Promotions);
        db.BlockedSlots.AddRange(snapshot.BlockedSlots);
        db.ClientPackages.AddRange(snapshot.ClientPackages);
        db.PackageFreezes.AddRange(snapshot.PackageFreezes);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private static bool AllBelongToTenant(ProjectionSnapshot snapshot)
    {
        var tenantId = snapshot.TenantId;
        return snapshot.Clients.All(item => item.TenantId == tenantId) && snapshot.Salons.All(item => item.TenantId == tenantId) &&
               snapshot.Employees.All(item => item.TenantId == tenantId) && snapshot.EmployeeSchedules.All(item => item.TenantId == tenantId) &&
               snapshot.EmployeeBreaks.All(item => item.TenantId == tenantId) && snapshot.Services.All(item => item.TenantId == tenantId) &&
               snapshot.EmployeeServiceOffers.All(item => item.TenantId == tenantId) && snapshot.Promotions.All(item => item.TenantId == tenantId) &&
               snapshot.BlockedSlots.All(item => item.TenantId == tenantId) && snapshot.ClientPackages.All(item => item.TenantId == tenantId) &&
               snapshot.PackageFreezes.All(item => item.TenantId == tenantId);
    }
}
