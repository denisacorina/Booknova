using Booknova.SharedKernel;

namespace Booknova.Domain.Marketplace;

public class MarketplacePromotion : TenantAggregateRoot
{
    public Guid SalonId { get; private set; }
    public Guid? ServiceId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public decimal DiscountPercent { get; private set; }
    public DateTime StartsAt { get; private set; }
    public DateTime EndsAt { get; private set; }
    public bool IsPublished { get; private set; }

    protected MarketplacePromotion() { }

    public MarketplacePromotion(Guid tenantId, Guid salonId, Guid? serviceId, string title, decimal discountPercent, DateTime startsAt, DateTime endsAt)
        : base(tenantId)
    {
        SalonId = salonId;
        ServiceId = serviceId;
        Title = title;
        DiscountPercent = Math.Clamp(discountPercent, 0, 100);
        StartsAt = startsAt;
        EndsAt = endsAt;
        IsPublished = true;
    }

    public bool IsActive(DateTime nowUtc) => IsPublished && StartsAt <= nowUtc && EndsAt >= nowUtc;
}
