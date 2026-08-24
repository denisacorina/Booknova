using Booknova.BookingService.Domain;
using Microsoft.EntityFrameworkCore;

namespace Booknova.BookingService.Persistence;

public sealed class BookingDbContext(DbContextOptions<BookingDbContext> options) : DbContext(options)
{
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<BookingSlot> BookingSlots => Set<BookingSlot>();
    public DbSet<TemporaryHold> TemporaryHolds => Set<TemporaryHold>();
    public DbSet<PackageReservation> PackageReservations => Set<PackageReservation>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<BookingAutomationMarker> BookingAutomationMarkers => Set<BookingAutomationMarker>();
    public DbSet<ClientProjection> Clients => Set<ClientProjection>();
    public DbSet<SalonProjection> Salons => Set<SalonProjection>();
    public DbSet<EmployeeProjection> Employees => Set<EmployeeProjection>();
    public DbSet<EmployeeScheduleProjection> EmployeeSchedules => Set<EmployeeScheduleProjection>();
    public DbSet<EmployeeBreakProjection> EmployeeBreaks => Set<EmployeeBreakProjection>();
    public DbSet<ServiceProjection> Services => Set<ServiceProjection>();
    public DbSet<EmployeeServiceOfferProjection> EmployeeServiceOffers => Set<EmployeeServiceOfferProjection>();
    public DbSet<PromotionProjection> Promotions => Set<PromotionProjection>();
    public DbSet<BlockedSlotProjection> BlockedSlots => Set<BlockedSlotProjection>();
    public DbSet<ClientPackageProjection> ClientPackages => Set<ClientPackageProjection>();
    public DbSet<PackageFreezeProjection> PackageFreezes => Set<PackageFreezeProjection>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var booking = modelBuilder.Entity<Booking>();
        booking.ToTable("bookings");
        booking.HasKey(item => item.Id);
        booking.Property(item => item.Status).HasConversion<string>().HasMaxLength(20);
        booking.Property(item => item.AdvancePaymentStatus).HasConversion<string>().HasMaxLength(20);
        booking.Property(item => item.Source).HasConversion<string>().HasMaxLength(32);
        booking.Property(item => item.TotalAmount).HasPrecision(18, 2);
        booking.Property(item => item.AdvancePaymentAmount).HasPrecision(18, 2);
        booking.Property(item => item.Currency).HasMaxLength(3);
        booking.Property(item => item.Notes).HasMaxLength(1000);
        booking.Property(item => item.CancellationReason).HasMaxLength(500);
        booking.HasMany(item => item.Slots).WithOne().HasForeignKey(item => item.BookingId).OnDelete(DeleteBehavior.Cascade);
        booking.Navigation(item => item.Slots).UsePropertyAccessMode(PropertyAccessMode.Field);
        booking.HasIndex(item => new { item.TenantId, item.SalonId, item.StartsAtUtc });
        booking.HasIndex(item => new { item.TenantId, item.EmployeeId, item.StartsAtUtc });
        booking.HasIndex(item => new { item.TenantId, item.ClientId });

        var slot = modelBuilder.Entity<BookingSlot>();
        slot.ToTable("booking_slots");
        slot.HasKey(item => item.Id);
        slot.Property(item => item.Amount).HasPrecision(18, 2);
        slot.Property(item => item.Currency).HasMaxLength(3);
        slot.HasIndex(item => item.BookingId);

        ConfigureSimple<TemporaryHold>(modelBuilder, "temporary_holds");
        modelBuilder.Entity<TemporaryHold>().Property(item => item.SessionKey).HasMaxLength(200);
        modelBuilder.Entity<TemporaryHold>().HasIndex(item => new { item.TenantId, item.EmployeeId, item.ExpiresAtUtc });
        ConfigureSimple<PackageReservation>(modelBuilder, "package_reservations");
        modelBuilder.Entity<PackageReservation>().Property(item => item.Status).HasConversion<string>().HasMaxLength(20);
        modelBuilder.Entity<PackageReservation>().HasIndex(item => new { item.TenantId, item.PackageId, item.BookingId });

        ConfigureSimple<OutboxMessage>(modelBuilder, "outbox_messages");
        modelBuilder.Entity<OutboxMessage>().Property(item => item.EventType).HasMaxLength(150);
        modelBuilder.Entity<OutboxMessage>().Property(item => item.CorrelationId).HasMaxLength(128);
        modelBuilder.Entity<OutboxMessage>().Property(item => item.Payload).HasColumnType("jsonb");
        modelBuilder.Entity<OutboxMessage>().HasIndex(item => new { item.PublishedAtUtc, item.OccurredAtUtc });

        ConfigureSimple<BookingAutomationMarker>(modelBuilder, "booking_automation_markers");
        modelBuilder.Entity<BookingAutomationMarker>().Property(item => item.Kind).HasMaxLength(40);
        modelBuilder.Entity<BookingAutomationMarker>().HasIndex(item => new { item.BookingId, item.Kind }).IsUnique();

        ConfigureProjection<ClientProjection>(modelBuilder, "client_projections");
        ConfigureProjection<SalonProjection>(modelBuilder, "salon_projections");
        ConfigureProjection<EmployeeProjection>(modelBuilder, "employee_projections");
        ConfigureProjection<EmployeeScheduleProjection>(modelBuilder, "employee_schedule_projections");
        ConfigureProjection<EmployeeBreakProjection>(modelBuilder, "employee_break_projections");
        ConfigureProjection<ServiceProjection>(modelBuilder, "service_projections");
        ConfigureProjection<EmployeeServiceOfferProjection>(modelBuilder, "employee_service_offer_projections");
        ConfigureProjection<PromotionProjection>(modelBuilder, "promotion_projections");
        ConfigureProjection<BlockedSlotProjection>(modelBuilder, "blocked_slot_projections");
        ConfigureProjection<ClientPackageProjection>(modelBuilder, "client_package_projections");
        ConfigureProjection<PackageFreezeProjection>(modelBuilder, "package_freeze_projections");

        modelBuilder.Entity<SalonProjection>().Property(item => item.AdvancePaymentAmount).HasPrecision(18, 2);
        modelBuilder.Entity<EmployeeProjection>().Property(item => item.AdvancePaymentAmount).HasPrecision(18, 2);
        modelBuilder.Entity<ServiceProjection>().Property(item => item.PriceAmount).HasPrecision(18, 2);
        modelBuilder.Entity<EmployeeServiceOfferProjection>().Property(item => item.BasePrice).HasPrecision(18, 2);
        modelBuilder.Entity<EmployeeServiceOfferProjection>().Property(item => item.EffectivePrice).HasPrecision(18, 2);
        modelBuilder.Entity<PromotionProjection>().Property(item => item.DiscountPercent).HasPrecision(5, 2);
    }

    private static void ConfigureSimple<TEntity>(ModelBuilder modelBuilder, string table)
        where TEntity : class
    {
        modelBuilder.Entity<TEntity>().ToTable(table);
        modelBuilder.Entity<TEntity>().HasKey("Id");
    }

    private static void ConfigureProjection<TEntity>(ModelBuilder modelBuilder, string table)
        where TEntity : class
    {
        ConfigureSimple<TEntity>(modelBuilder, table);
        modelBuilder.Entity<TEntity>().HasIndex("TenantId");
    }
}
