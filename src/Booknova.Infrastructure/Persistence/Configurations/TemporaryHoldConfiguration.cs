using Booknova.Domain.Bookings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Booknova.Infrastructure.Persistence.Configurations;

public class TemporaryHoldConfiguration : IEntityTypeConfiguration<TemporaryHold>
{
    public void Configure(EntityTypeBuilder<TemporaryHold> builder)
    {
        builder.ToTable("TemporaryHolds");
        builder.HasKey(h => h.Id);

        builder.OwnsOne(h => h.TimeSlot, ts =>
        {
            ts.Property(t => t.Start).HasColumnName("StartsAt").IsRequired();
            ts.Property(t => t.End).HasColumnName("EndsAt").IsRequired();
        });

        builder.Property(h => h.SessionKey).HasMaxLength(200).IsRequired();
        builder.HasIndex(h => h.SessionKey);
        builder.HasIndex(h => new { h.EmployeeId, h.TenantId });
        builder.HasIndex(h => h.ExpiresAt);
    }
}
