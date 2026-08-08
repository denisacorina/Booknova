using Booknova.Domain.Packages;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Booknova.Infrastructure.Persistence.Configurations;

public class PackageReservationConfiguration : IEntityTypeConfiguration<PackageReservation>
{
    public void Configure(EntityTypeBuilder<PackageReservation> builder)
    {
        builder.ToTable("PackageReservations");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Status)
            .HasConversion<string>()
            .HasMaxLength(16)
            .HasDefaultValue(PackageReservationStatus.Reserved);
        builder.HasIndex(r => new { r.BookingId, r.ClientPackageId, r.TenantId });
    }
}

