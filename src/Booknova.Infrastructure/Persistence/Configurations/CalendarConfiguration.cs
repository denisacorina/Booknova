using Booknova.Domain.Calendar;
using Booknova.Domain.Calendar.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Booknova.Infrastructure.Persistence.Configurations;

public class CalendarEntryConfiguration : IEntityTypeConfiguration<CalendarEntry>
{
    public void Configure(EntityTypeBuilder<CalendarEntry> builder)
    {
        builder.ToTable("CalendarEntries");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Title).HasMaxLength(300).IsRequired();

        builder.Property(e => e.Type)
            .HasConversion<string>()
            .HasMaxLength(30)
            .HasDefaultValue(EntryType.Appointment);

        builder.OwnsOne(e => e.TimeSlot, ts =>
        {
            ts.Property(t => t.Start).HasColumnName("StartsAt").IsRequired();
            ts.Property(t => t.End).HasColumnName("EndsAt").IsRequired();
        });

        builder.OwnsOne(e => e.Color, c =>
            c.Property(x => x.Hex).HasColumnName("ColorHex").HasMaxLength(7));

        builder.HasIndex(e => new { e.SalonId, e.TenantId });
        builder.HasIndex(e => new { e.EmployeeId, e.TenantId });
    }
}

public class BlockedSlotConfiguration : IEntityTypeConfiguration<BlockedSlot>
{
    public void Configure(EntityTypeBuilder<BlockedSlot> builder)
    {
        builder.ToTable("BlockedSlots");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.Reason).HasMaxLength(500);

        builder.OwnsOne(s => s.TimeSlot, ts =>
        {
            ts.Property(t => t.Start).HasColumnName("StartsAt").IsRequired();
            ts.Property(t => t.End).HasColumnName("EndsAt").IsRequired();
        });

        builder.HasIndex(s => new { s.SalonId, s.TenantId });
    }
}
