using Booknova.Domain.Marketing;
using Booknova.Domain.Marketing.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Booknova.Infrastructure.Persistence.Configurations;

public class CampaignConfiguration : IEntityTypeConfiguration<Campaign>
{
    public void Configure(EntityTypeBuilder<Campaign> builder)
    {
        builder.ToTable("Campaigns");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(c => c.Type)
            .HasConversion<string>()
            .HasMaxLength(10)
            .HasDefaultValue(CampaignType.Email);

        builder.Property(c => c.TargetSegment)
            .HasConversion<string>()
            .HasMaxLength(30)
            .HasDefaultValue(CampaignSegment.AllClients);

        builder.Property(c => c.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(CampaignStatus.Draft);

        builder.Property(c => c.SubjectLine)
            .HasMaxLength(500);

        builder.Property(c => c.Body)
            .IsRequired()
            .HasColumnType("text");

        builder.HasIndex(c => c.TenantId);
        builder.HasIndex(c => new { c.TenantId, c.Status });
    }
}
