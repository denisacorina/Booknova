using Booknova.SharedKernel;

namespace Booknova.Domain.Academy;

public class CourseEnrollmentDocument : TenantAggregateRoot
{
    public Guid EnrollmentId { get; private set; }
    public string DocumentType { get; private set; } = string.Empty;
    public string FileName { get; private set; } = string.Empty;
    public string StoragePath { get; private set; } = string.Empty;
    public string MimeType { get; private set; } = string.Empty;
    public long FileSizeBytes { get; private set; }
    public CourseDocumentStatus Status { get; private set; } = CourseDocumentStatus.Uploaded;
    public DateTime? ReviewedAtUtc { get; private set; }
    public string? ReviewerNote { get; private set; }

    protected CourseEnrollmentDocument() { }

    public CourseEnrollmentDocument(
        Guid tenantId,
        Guid enrollmentId,
        string documentType,
        string fileName,
        string storagePath,
        string mimeType,
        long fileSizeBytes) : base(tenantId)
    {
        EnrollmentId = enrollmentId;
        DocumentType = documentType.Trim();
        FileName = fileName.Trim();
        StoragePath = storagePath.Trim();
        MimeType = mimeType.Trim();
        FileSizeBytes = fileSizeBytes;
    }

    public void MarkUnderReview()
    {
        Status = CourseDocumentStatus.UnderReview;
        SetUpdatedAt();
    }

    public void Approve(string? note)
    {
        Status = CourseDocumentStatus.Approved;
        ReviewerNote = note;
        ReviewedAtUtc = DateTime.UtcNow;
        SetUpdatedAt();
    }

    public void Reject(string note)
    {
        Status = CourseDocumentStatus.Rejected;
        ReviewerNote = note;
        ReviewedAtUtc = DateTime.UtcNow;
        SetUpdatedAt();
    }
}

public enum CourseDocumentStatus
{
    Missing = 0,
    Uploaded = 1,
    UnderReview = 2,
    Approved = 3,
    Rejected = 4,
    Expired = 5
}
