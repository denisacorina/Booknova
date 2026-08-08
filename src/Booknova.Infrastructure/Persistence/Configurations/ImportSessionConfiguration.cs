using Booknova.Domain.Import;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Booknova.Infrastructure.Persistence.Configurations;

public class ImportSessionConfiguration : IEntityTypeConfiguration<ImportSession>
{
    public void Configure(EntityTypeBuilder<ImportSession> builder)
    {
        builder.ToTable("ImportSessions");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.FileName).HasMaxLength(500).IsRequired();
        builder.Property(s => s.Status).HasMaxLength(20).IsRequired();
        builder.Property(s => s.ErrorsJson).HasColumnType("text").IsRequired();
        builder.Property(s => s.WarningsJson).HasColumnType("text").IsRequired();
        builder.Property(s => s.ParsedRowsJson).HasColumnType("text").IsRequired();
        builder.Property(s => s.ImportedClientIdsJson).HasColumnType("text").IsRequired();

        builder.HasIndex(s => s.TenantId);
        builder.HasIndex(s => new { s.TenantId, s.Status });
    }
}
