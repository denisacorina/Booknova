using Booknova.Domain.Bookings;
using Booknova.Domain.Bookings.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Booknova.Infrastructure.Persistence.Configurations;

public class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.ToTable("Bookings");
        builder.HasKey(b => b.Id);

        builder.OwnsOne(b => b.TimeSlot, ts =>
        {
            ts.Property(t => t.Start).HasColumnName("StartsAt").IsRequired();
            ts.Property(t => t.End).HasColumnName("EndsAt").IsRequired();
        });

        builder.OwnsOne(b => b.TotalPrice, m =>
        {
            m.Property(p => p.Amount).HasColumnName("TotalPriceAmount").HasPrecision(18, 2);
            m.Property(p => p.Currency).HasColumnName("TotalPriceCurrency").HasMaxLength(3);
        });

        builder.Property(b => b.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(BookingStatus.Pending);
        builder.Property(b => b.Source)
            .HasConversion<string>()
            .HasMaxLength(32)
            .HasDefaultValue(BookingSource.ClientPortal);

        builder.Property(b => b.Notes).HasMaxLength(1000);
        builder.Property(b => b.CancellationReason).HasMaxLength(500);
        builder.Property(b => b.AdvancePaymentAmount).HasPrecision(18, 2);
        builder.Property(b => b.AdvancePaymentStatus)
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(PaymentStatus.NotRequired);
        builder.Property(b => b.StartedAt);
        builder.Property(b => b.AdvancePaymentReceivedAt);

        builder.HasMany(b => b.Slots)
            .WithOne()
            .HasForeignKey(s => s.BookingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(b => new { b.EmployeeId, b.TenantId });
        builder.HasIndex(b => new { b.ClientId, b.TenantId });
        builder.HasIndex(b => new { b.ClientPackageId, b.TenantId });
    }
}
