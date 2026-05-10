using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Bookings;
using Booknova.Domain.Calendar;
using Booknova.Domain.Clients;
using Booknova.Domain.Employees;
using Booknova.Domain.Identity;
using Booknova.Domain.Salons;
using Booknova.Domain.Tenants;
using Booknova.SharedKernel;
using MediatR;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Booknova.Infrastructure.Persistence;

public class AppDbContext(
    DbContextOptions<AppDbContext> options,
    ICurrentTenantService currentTenant,
    IPublisher publisher)
    : IdentityDbContext<AppUser, AppRole, Guid>(options), IUnitOfWork
{
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<TenantSubscription> TenantSubscriptions => Set<TenantSubscription>();
    public DbSet<Salon> Salons => Set<Salon>();
    public DbSet<SalonLocation> SalonLocations => Set<SalonLocation>();
    public DbSet<WorkingHours> WorkingHours => Set<WorkingHours>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<EmployeeSchedule> EmployeeSchedules => Set<EmployeeSchedule>();
    public DbSet<Break> Breaks => Set<Break>();
    public DbSet<Holiday> Holidays => Set<Holiday>();
    public DbSet<Domain.Services.Service> Services => Set<Domain.Services.Service>();
    public DbSet<Domain.Services.ServiceCategory> ServiceCategories => Set<Domain.Services.ServiceCategory>();
    public DbSet<Domain.Services.ServicePackage> ServicePackages => Set<Domain.Services.ServicePackage>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<BookingSlot> BookingSlots => Set<BookingSlot>();
    public DbSet<TemporaryHold> TemporaryHolds => Set<TemporaryHold>();
    public DbSet<CalendarEntry> CalendarEntries => Set<CalendarEntry>();
    public DbSet<BlockedSlot> BlockedSlots => Set<BlockedSlot>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<ClientNote> ClientNotes => Set<ClientNote>();
    public DbSet<ClientPreference> ClientPreferences => Set<ClientPreference>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        ApplyTenantFilters(builder);
    }

    public override async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        var domainEvents = ChangeTracker.Entries<BaseEntity>()
            .SelectMany(e => e.Entity.DomainEvents)
            .ToList();

        var result = await base.SaveChangesAsync(ct);

        foreach (var domainEvent in domainEvents)
            await publisher.Publish(domainEvent, ct);

        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
            entry.Entity.ClearDomainEvents();

        return result;
    }

    private void ApplyTenantFilters(ModelBuilder builder)
    {
        builder.Entity<Salon>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
        builder.Entity<SalonLocation>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
        builder.Entity<WorkingHours>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
        builder.Entity<Employee>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
        builder.Entity<EmployeeSchedule>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
        builder.Entity<Break>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
        builder.Entity<Holiday>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
        builder.Entity<Domain.Services.Service>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
        builder.Entity<Domain.Services.ServiceCategory>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
        builder.Entity<Domain.Services.ServicePackage>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
        builder.Entity<Booking>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
        builder.Entity<BookingSlot>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
        builder.Entity<TemporaryHold>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
        builder.Entity<CalendarEntry>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
        builder.Entity<BlockedSlot>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
        builder.Entity<Client>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
        builder.Entity<ClientNote>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
        builder.Entity<ClientPreference>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
    }
}
