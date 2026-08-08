using Booknova.Domain.Admin;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Booknova.Infrastructure.Persistence.Configurations.Admin;

public class CountryTaxSettingConfiguration : IEntityTypeConfiguration<CountryTaxSetting>
{
    public void Configure(EntityTypeBuilder<CountryTaxSetting> builder)
    {
        builder.ToTable("CountryTaxSettings");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.CountryCode).HasMaxLength(2).IsRequired();
        builder.Property(x => x.CountryName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Property(x => x.TaxPercent).HasPrecision(5, 2);
        builder.HasIndex(x => x.CountryCode).IsUnique();
    }
}
