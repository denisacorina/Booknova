using Booknova.Domain.Academy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Booknova.Infrastructure.Persistence.Configurations;

public class CourseConfiguration : IEntityTypeConfiguration<Course>
{
    public void Configure(EntityTypeBuilder<Course> builder)
    {
        builder.ToTable("Courses");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.TrainerName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Location).HasMaxLength(400).IsRequired();
        builder.Property(x => x.Curriculum).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.RequiredDocumentsCsv).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.CancellationPolicy).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.Price).HasPrecision(18, 2);
        builder.Property(x => x.DepositAmount).HasPrecision(18, 2);
    }
}

public class CourseEnrollmentConfiguration : IEntityTypeConfiguration<CourseEnrollment>
{
    public void Configure(EntityTypeBuilder<CourseEnrollment> builder)
    {
        builder.ToTable("CourseEnrollments");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.LastName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Phone).HasMaxLength(50).IsRequired();
        builder.Property(x => x.PaymentMethod).HasMaxLength(50);
        builder.Property(x => x.PaymentReference).HasMaxLength(200);
        builder.Property(x => x.ReviewerNote).HasMaxLength(2000);
        builder.Property(x => x.AmountDue).HasPrecision(18, 2);
        builder.Property(x => x.AmountPaid).HasPrecision(18, 2);
        builder.HasIndex(x => new { x.CourseId, x.ClientId }).IsUnique();
    }
}

public class CourseEnrollmentDocumentConfiguration : IEntityTypeConfiguration<CourseEnrollmentDocument>
{
    public void Configure(EntityTypeBuilder<CourseEnrollmentDocument> builder)
    {
        builder.ToTable("CourseEnrollmentDocuments");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.DocumentType).HasMaxLength(100).IsRequired();
        builder.Property(x => x.FileName).HasMaxLength(260).IsRequired();
        builder.Property(x => x.StoragePath).HasMaxLength(800).IsRequired();
        builder.Property(x => x.MimeType).HasMaxLength(100).IsRequired();
        builder.Property(x => x.ReviewerNote).HasMaxLength(2000);
        builder.HasIndex(x => x.EnrollmentId);
    }
}
