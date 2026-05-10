using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Booknova.Infrastructure.Persistence.Configurations;

public class ServiceConfiguration : IEntityTypeConfiguration<Domain.Services.Service>
{
    public void Configure(EntityTypeBuilder<Domain.Services.Service> builder)
    {
        builder.ToTable("Services");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.Name).HasMaxLength(200).IsRequired();
        builder.Property(s => s.Description).HasMaxLength(2000);

        builder.OwnsOne(s => s.Price, m =>
        {
            m.Property(p => p.Amount).HasColumnName("PriceAmount").HasPrecision(18, 2);
            m.Property(p => p.Currency).HasColumnName("PriceCurrency").HasMaxLength(3);
        });

        builder.OwnsOne(s => s.Duration, d =>
            d.Property(x => x.Minutes).HasColumnName("DurationMinutes"));

        builder.OwnsOne(s => s.BufferTime, d =>
            d.Property(x => x.Minutes).HasColumnName("BufferTimeMinutes"));
    }
}
