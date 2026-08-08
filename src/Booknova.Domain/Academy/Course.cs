using Booknova.SharedKernel;

namespace Booknova.Domain.Academy;

public class Course : TenantAggregateRoot
{
    public Guid SalonId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string TrainerName { get; private set; } = string.Empty;
    public string Location { get; private set; } = string.Empty;
    public CourseDeliveryMode DeliveryMode { get; private set; } = CourseDeliveryMode.Offline;
    public DateTime StartAtUtc { get; private set; }
    public DateTime EndAtUtc { get; private set; }
    public int Capacity { get; private set; }
    public decimal Price { get; private set; }
    public decimal DepositAmount { get; private set; }
    public string Curriculum { get; private set; } = string.Empty;
    public string RequiredDocumentsCsv { get; private set; } = string.Empty;
    public CourseEnrollmentMode EnrollmentMode { get; private set; } = CourseEnrollmentMode.ApplicationRequired;
    public CourseVisibility Visibility { get; private set; } = CourseVisibility.Public;
    public string CancellationPolicy { get; private set; } = string.Empty;
    public bool CertificateEnabled { get; private set; }
    public bool IsActive { get; private set; } = true;

    protected Course() { }

    public Course(
        Guid tenantId,
        Guid salonId,
        string title,
        string description,
        string trainerName,
        string location,
        CourseDeliveryMode deliveryMode,
        DateTime startAtUtc,
        DateTime endAtUtc,
        int capacity,
        decimal price,
        decimal depositAmount,
        string curriculum,
        string requiredDocumentsCsv,
        CourseEnrollmentMode enrollmentMode,
        CourseVisibility visibility,
        string cancellationPolicy,
        bool certificateEnabled) : base(tenantId)
    {
        SalonId = salonId;
        Apply(
            title, description, trainerName, location, deliveryMode, startAtUtc, endAtUtc, capacity, price,
            depositAmount, curriculum, requiredDocumentsCsv, enrollmentMode, visibility, cancellationPolicy,
            certificateEnabled);
    }

    public void Update(
        string title,
        string description,
        string trainerName,
        string location,
        CourseDeliveryMode deliveryMode,
        DateTime startAtUtc,
        DateTime endAtUtc,
        int capacity,
        decimal price,
        decimal depositAmount,
        string curriculum,
        string requiredDocumentsCsv,
        CourseEnrollmentMode enrollmentMode,
        CourseVisibility visibility,
        string cancellationPolicy,
        bool certificateEnabled,
        bool isActive)
    {
        Apply(
            title, description, trainerName, location, deliveryMode, startAtUtc, endAtUtc, capacity, price,
            depositAmount, curriculum, requiredDocumentsCsv, enrollmentMode, visibility, cancellationPolicy,
            certificateEnabled);
        IsActive = isActive;
        SetUpdatedAt();
    }

    private void Apply(
        string title,
        string description,
        string trainerName,
        string location,
        CourseDeliveryMode deliveryMode,
        DateTime startAtUtc,
        DateTime endAtUtc,
        int capacity,
        decimal price,
        decimal depositAmount,
        string curriculum,
        string requiredDocumentsCsv,
        CourseEnrollmentMode enrollmentMode,
        CourseVisibility visibility,
        string cancellationPolicy,
        bool certificateEnabled)
    {
        if (endAtUtc <= startAtUtc) throw new ArgumentException("End date must be after start date.");
        if (capacity <= 0) throw new ArgumentException("Capacity must be greater than zero.");
        if (price < 0 || depositAmount < 0 || depositAmount > price) throw new ArgumentException("Invalid price/deposit values.");

        Title = title.Trim();
        Description = description.Trim();
        TrainerName = trainerName.Trim();
        Location = location.Trim();
        DeliveryMode = deliveryMode;
        StartAtUtc = startAtUtc;
        EndAtUtc = endAtUtc;
        Capacity = capacity;
        Price = price;
        DepositAmount = depositAmount;
        Curriculum = curriculum.Trim();
        RequiredDocumentsCsv = requiredDocumentsCsv.Trim();
        EnrollmentMode = enrollmentMode;
        Visibility = visibility;
        CancellationPolicy = cancellationPolicy.Trim();
        CertificateEnabled = certificateEnabled;
    }
}

public enum CourseDeliveryMode
{
    Online = 0,
    Offline = 1,
    Hybrid = 2
}

public enum CourseEnrollmentMode
{
    DirectBooking = 0,
    ApplicationRequired = 1,
    InviteOnly = 2
}

public enum CourseVisibility
{
    Public = 0,
    PrivateLink = 1,
    Hidden = 2,
    InviteOnly = 3
}
