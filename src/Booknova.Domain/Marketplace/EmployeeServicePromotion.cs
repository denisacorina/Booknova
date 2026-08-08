using Booknova.SharedKernel;

namespace Booknova.Domain.Marketplace;

public class EmployeeServicePromotion : TenantAggregateRoot
{
    public Guid EmployeeId { get; private set; }
    public Guid ServiceId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public decimal DiscountPercent { get; private set; }
    public DateTime StartsAt { get; private set; }
    public DateTime EndsAt { get; private set; }
    public bool IsActive { get; private set; }

    protected EmployeeServicePromotion() { }

    public EmployeeServicePromotion(
        Guid tenantId,
        Guid employeeId,
        Guid serviceId,
        string title,
        decimal discountPercent,
        DateTime startsAt,
        DateTime endsAt) : base(tenantId)
    {
        EmployeeId = employeeId;
        ServiceId = serviceId;
        Title = string.IsNullOrWhiteSpace(title) ? "Employee service promo" : title.Trim();
        DiscountPercent = Math.Clamp(discountPercent, 0, 100);
        StartsAt = startsAt;
        EndsAt = endsAt;
        IsActive = true;
    }

    public void Update(string title, decimal discountPercent, DateTime startsAt, DateTime endsAt, bool isActive)
    {
        Title = string.IsNullOrWhiteSpace(title) ? "Employee service promo" : title.Trim();
        DiscountPercent = Math.Clamp(discountPercent, 0, 100);
        StartsAt = startsAt;
        EndsAt = endsAt;
        IsActive = isActive;
        SetUpdatedAt();
    }

    public bool AppliesTo(Guid employeeId, Guid serviceId, DateTime whenUtc) =>
        IsActive
        && EmployeeId == employeeId
        && ServiceId == serviceId
        && StartsAt <= whenUtc
        && EndsAt >= whenUtc;
}
