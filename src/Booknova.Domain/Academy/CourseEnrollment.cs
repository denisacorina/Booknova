using Booknova.SharedKernel;

namespace Booknova.Domain.Academy;

public class CourseEnrollment : TenantAggregateRoot
{
    public Guid CourseId { get; private set; }
    public Guid ClientId { get; private set; }
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string Phone { get; private set; } = string.Empty;
    public CourseApplicationStatus Status { get; private set; } = CourseApplicationStatus.Draft;
    public decimal AmountDue { get; private set; }
    public decimal AmountPaid { get; private set; }
    public string? PaymentMethod { get; private set; }
    public string? PaymentReference { get; private set; }
    public DateTime? PaymentDueAtUtc { get; private set; }
    public DateTime? ReviewedAtUtc { get; private set; }
    public string? ReviewerNote { get; private set; }

    protected CourseEnrollment() { }

    public CourseEnrollment(
        Guid tenantId,
        Guid courseId,
        Guid clientId,
        string firstName,
        string lastName,
        string email,
        string phone,
        decimal amountDue) : base(tenantId)
    {
        CourseId = courseId;
        ClientId = clientId;
        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        Email = email.Trim();
        Phone = phone.Trim();
        AmountDue = amountDue;
    }

    public void Submit()
    {
        Status = CourseApplicationStatus.Submitted;
        SetUpdatedAt();
    }

    public void MarkUnderReview()
    {
        Status = CourseApplicationStatus.UnderReview;
        SetUpdatedAt();
    }

    public void RequestMoreInfo(string note)
    {
        Status = CourseApplicationStatus.MoreInfoRequested;
        ReviewerNote = note;
        ReviewedAtUtc = DateTime.UtcNow;
        SetUpdatedAt();
    }

    public void Approve(bool requiresDeposit, DateTime? dueAtUtc)
    {
        Status = requiresDeposit ? CourseApplicationStatus.DepositPending : CourseApplicationStatus.Approved;
        PaymentDueAtUtc = dueAtUtc;
        ReviewedAtUtc = DateTime.UtcNow;
        SetUpdatedAt();
    }

    public void Reject(string note)
    {
        Status = CourseApplicationStatus.Rejected;
        ReviewerNote = note;
        ReviewedAtUtc = DateTime.UtcNow;
        SetUpdatedAt();
    }

    public void MarkWaitlisted(string note)
    {
        Status = CourseApplicationStatus.Waitlisted;
        ReviewerNote = note;
        ReviewedAtUtc = DateTime.UtcNow;
        SetUpdatedAt();
    }

    public void RegisterPayment(decimal amount, string paymentMethod, string? paymentReference)
    {
        if (amount <= 0) throw new ArgumentException("Amount must be greater than zero.");
        AmountPaid += amount;
        PaymentMethod = paymentMethod;
        PaymentReference = paymentReference;

        if (AmountPaid >= AmountDue)
        {
            Status = CourseApplicationStatus.Confirmed;
        }
        else if (Status is CourseApplicationStatus.Approved or CourseApplicationStatus.DepositPending)
        {
            Status = CourseApplicationStatus.DepositPending;
        }

        SetUpdatedAt();
    }
}

public enum CourseApplicationStatus
{
    Draft = 0,
    Submitted = 1,
    UnderReview = 2,
    MoreInfoRequested = 3,
    InterviewRequired = 4,
    Approved = 5,
    Rejected = 6,
    DepositPending = 7,
    Confirmed = 8,
    Waitlisted = 9,
    Cancelled = 10
}
