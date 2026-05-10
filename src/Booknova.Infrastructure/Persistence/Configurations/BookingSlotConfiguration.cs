using Booknova.Domain.Bookings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Booknova.Infrastructure.Persistence.Configurations;

public class BookingSlotConfiguration : IEntityTypeConfiguration<BookingSlot>
{
    public void Configure(EntityTypeBuilder<BookingSlot> builder)
    {
        builder.ToTable("BookingSlots");
        builder.HasKey(s => s.Id);

        builder.OwnsOne(s => s.TimeSlot, ts =>
        {
            ts.Property(t => t.Start).HasColumnName("StartsAt").IsRequired();
            ts.Property(t => t.End).HasColumnName("EndsAt").IsRequired();
        });

        builder.OwnsOne(s => s.Price, m =>
        {
            m.Property(p => p.Amount).HasColumnName("PriceAmount").HasPrecision(18, 2);
            m.Property(p => p.Currency).HasColumnName("PriceCurrency").HasMaxLength(3);
        });

        builder.HasIndex(s => s.BookingId);
        builder.HasIndex(s => new { s.EmployeeId, s.TenantId });
    }
}
