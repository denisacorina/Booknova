using Booknova.Domain.WhiteLabel;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Booknova.Infrastructure.Persistence.Configurations.WhiteLabel;

public class WhiteLabelSettingConfiguration : IEntityTypeConfiguration<WhiteLabelSetting>
{
    public void Configure(EntityTypeBuilder<WhiteLabelSetting> builder)
    {
        builder.ToTable("WhiteLabelSettings");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.PrimaryColor).HasMaxLength(20).IsRequired();
        builder.Property(x => x.SecondaryColor).HasMaxLength(20).IsRequired();
        builder.Property(x => x.CustomDomain).HasMaxLength(200);
        builder.Property(x => x.DefaultCountryCode).HasMaxLength(8).IsRequired();
        builder.Property(x => x.DefaultCurrencyCode).HasMaxLength(8).IsRequired();
        builder.Property(x => x.SupportedLanguagesCsv).HasMaxLength(500).IsRequired();
        builder.HasIndex(x => x.TenantId).IsUnique();
    }
}
