using Booknova.Domain.Packages;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Booknova.Infrastructure.Persistence.Configurations;

public class ClientPackageConfiguration : IEntityTypeConfiguration<ClientPackage>
{
    public void Configure(EntityTypeBuilder<ClientPackage> builder)
    {
        builder.ToTable("ClientPackages");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Title).HasMaxLength(200).IsRequired();
        builder.Property(p => p.IsActive).HasDefaultValue(true);

        builder.HasMany(p => p.Reservations)
            .WithOne()
            .HasForeignKey(r => r.ClientPackageId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(p => p.FreezePeriods)
            .WithOne()
            .HasForeignKey(f => f.ClientPackageId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(p => new { p.ClientId, p.TenantId });
        builder.HasIndex(p => new { p.SalonId, p.TenantId });
    }
}

