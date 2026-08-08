using Booknova.Domain.Salons;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Booknova.Infrastructure.Persistence.Configurations;

public class SalonConfiguration : IEntityTypeConfiguration<Salon>
{
    public void Configure(EntityTypeBuilder<Salon> builder)
    {
        builder.ToTable("Salons");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.Name).HasMaxLength(200).IsRequired();
        builder.Property(s => s.Description).HasMaxLength(2000);
        builder.Property(s => s.ContactEmail).HasMaxLength(256);
        builder.Property(s => s.Website).HasMaxLength(500);
        builder.Property(s => s.LogoUrl).HasMaxLength(1000);
        builder.Property(s => s.AdvancePaymentAmount).HasPrecision(18, 2);
        builder.Property(s => s.TimeZoneId).HasMaxLength(100).HasDefaultValue("UTC");

        builder.OwnsOne(s => s.Phone, p => p.Property(x => x.Value).HasColumnName("Phone").HasMaxLength(20));

        builder.HasMany(s => s.Locations)
            .WithOne()
            .HasForeignKey(l => l.SalonId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(s => new { s.TenantId, s.IsActive });
    }
}
