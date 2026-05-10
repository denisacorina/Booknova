using Booknova.Domain.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Booknova.Infrastructure.Persistence.Configurations;

public class ServiceCategoryConfiguration : IEntityTypeConfiguration<ServiceCategory>
{
    public void Configure(EntityTypeBuilder<ServiceCategory> builder)
    {
        builder.ToTable("ServiceCategories");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Name).HasMaxLength(100).IsRequired();
        builder.Property(c => c.ColorHex).HasMaxLength(7);
        builder.HasIndex(c => new { c.SalonId, c.TenantId });
    }
}

public class ServicePackageConfiguration : IEntityTypeConfiguration<ServicePackage>
{
    public void Configure(EntityTypeBuilder<ServicePackage> builder)
    {
        builder.ToTable("ServicePackages");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Name).HasMaxLength(200).IsRequired();

        builder.OwnsOne(p => p.Price, m =>
        {
            m.Property(x => x.Amount).HasColumnName("PriceAmount").HasPrecision(18, 2);
            m.Property(x => x.Currency).HasColumnName("PriceCurrency").HasMaxLength(3);
        });

        // ServiceIds is backed by a private List<Guid> field — store as JSON array in PostgreSQL
        builder.Property<List<Guid>>("_serviceIds")
            .HasColumnName("ServiceIds")
            .HasColumnType("jsonb")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(p => new { p.SalonId, p.TenantId });
    }
}
