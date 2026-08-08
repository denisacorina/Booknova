using Booknova.Domain.AdvancedBooking;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Booknova.Infrastructure.Persistence.Configurations.AdvancedBooking;

public class WaitlistEntryConfiguration : IEntityTypeConfiguration<WaitlistEntry>
{
    public void Configure(EntityTypeBuilder<WaitlistEntry> builder)
    {
        builder.ToTable("WaitlistEntries");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.NotifiedAt);
        builder.Property(x => x.ExpiresAt);
        builder.HasIndex(x => new { x.TenantId, x.SalonId, x.Date });
    }
}
