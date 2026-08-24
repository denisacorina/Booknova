using Booknova.Application.Common.Interfaces;
using Booknova.Domain.AuditLogs;
using Booknova.Domain.Bookings;
using Booknova.Domain.Calendar;
using Booknova.Domain.Clients;
using Booknova.Domain.Employees;
using Booknova.Domain.Loyalty;
using Booknova.Domain.Marketplace;
using Booknova.Domain.Reviews;
using Booknova.Domain.WhiteLabel;
using Booknova.Domain.AdvancedBooking;
using Booknova.Domain.Admin;
using Booknova.Domain.Identity;
using Booknova.Domain.Import;
using Booknova.Domain.Notifications;
using Booknova.Domain.Packages;
using Booknova.Domain.Academy;
using Booknova.Domain.Marketing;
using Booknova.Domain.Salons;
using Booknova.Domain.Tenants;
using Booknova.SharedKernel;
using Booknova.Infrastructure.Persistence.Integration;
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
    public DbSet<MarketplacePromotion> MarketplacePromotions => Set<MarketplacePromotion>();
    public DbSet<EmployeeServicePromotion> EmployeeServicePromotions => Set<EmployeeServicePromotion>();
    public DbSet<Booknova.Domain.Services.EmployeeServiceOffer> EmployeeServiceOffers => Set<Booknova.Domain.Services.EmployeeServiceOffer>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<WhiteLabelSetting> WhiteLabelSettings => Set<WhiteLabelSetting>();
    public DbSet<WaitlistEntry> WaitlistEntries => Set<WaitlistEntry>();
    public DbSet<QueueEntry> QueueEntries => Set<QueueEntry>();
    public DbSet<FamilyMember> FamilyMembers => Set<FamilyMember>();
    public DbSet<RecurringBookingTemplate> RecurringBookingTemplates => Set<RecurringBookingTemplate>();
    public DbSet<LoyaltyWallet> LoyaltyWallets => Set<LoyaltyWallet>();
    public DbSet<ReferralRecord> ReferralRecords => Set<ReferralRecord>();
    public DbSet<TenantModeration> TenantModerations => Set<TenantModeration>();
    public DbSet<CountryTaxSetting> CountryTaxSettings => Set<CountryTaxSetting>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<ImportSession> ImportSessions => Set<ImportSession>();
    public DbSet<ClientPackage> ClientPackages => Set<ClientPackage>();
    public DbSet<PackageReservation> PackageReservations => Set<PackageReservation>();
    public DbSet<PackageFreezePeriod> PackageFreezePeriods => Set<PackageFreezePeriod>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<CourseEnrollment> CourseEnrollments => Set<CourseEnrollment>();
    public DbSet<CourseEnrollmentDocument> CourseEnrollmentDocuments => Set<CourseEnrollmentDocument>();
    public DbSet<Campaign> Campaigns => Set<Campaign>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<ProcessedIntegrationEvent> ProcessedIntegrationEvents => Set<ProcessedIntegrationEvent>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        builder.Entity<ProcessedIntegrationEvent>(entity =>
        {
            entity.ToTable("ProcessedIntegrationEvents");
            entity.HasKey(item => item.EventId);
            entity.Property(item => item.EventType).HasMaxLength(150);
            entity.HasIndex(item => item.ProcessedAtUtc);
        });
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
        builder.Entity<MarketplacePromotion>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
        builder.Entity<EmployeeServicePromotion>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
        builder.Entity<Review>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
        builder.Entity<WhiteLabelSetting>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
        builder.Entity<WaitlistEntry>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
        builder.Entity<QueueEntry>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
        builder.Entity<FamilyMember>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
        builder.Entity<RecurringBookingTemplate>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
        builder.Entity<LoyaltyWallet>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
        builder.Entity<ReferralRecord>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
        builder.Entity<Booknova.Domain.Services.EmployeeServiceOffer>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
        builder.Entity<Notification>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
        builder.Entity<ImportSession>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
        builder.Entity<ClientPackage>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
        builder.Entity<PackageReservation>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
        builder.Entity<PackageFreezePeriod>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
        builder.Entity<Course>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
        builder.Entity<CourseEnrollment>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
        builder.Entity<CourseEnrollmentDocument>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
        builder.Entity<Campaign>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
    }
}
