using Booknova.SharedKernel;

namespace Booknova.Domain.Reviews;

public class Review : TenantAggregateRoot
{
    public Guid BookingId { get; private set; }
    public Guid SalonId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public Guid ClientId { get; private set; }
    public int Rating { get; private set; }
    public string Comment { get; private set; } = string.Empty;
    public bool IsVerified { get; private set; }
    public bool IsModerated { get; private set; }
    public bool IsHidden { get; private set; }

    protected Review() { }

    public Review(Guid tenantId, Guid bookingId, Guid salonId, Guid employeeId, Guid clientId, int rating, string comment, bool isVerified)
        : base(tenantId)
    {
        BookingId = bookingId;
        SalonId = salonId;
        EmployeeId = employeeId;
        ClientId = clientId;
        Rating = Math.Clamp(rating, 1, 5);
        Comment = comment;
        IsVerified = isVerified;
    }

    public void Moderate(bool hide)
    {
        IsModerated = true;
        IsHidden = hide;
        SetUpdatedAt();
    }
}
