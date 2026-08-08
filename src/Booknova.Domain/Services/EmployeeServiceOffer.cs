using System;
using Booknova.SharedKernel;

namespace Booknova.Domain.Services;

public sealed class EmployeeServiceOffer : TenantEntity
{
    protected EmployeeServiceOffer() { }

    public EmployeeServiceOffer(Guid tenantId, Guid salonId, Guid employeeId, Guid serviceId, decimal basePrice, int durationMinutes)
        : base(tenantId)
    {
        SalonId = salonId;
        EmployeeId = employeeId;
        ServiceId = serviceId;
        BasePrice = basePrice;
        EffectivePrice = basePrice;
        DurationMinutes = durationMinutes;
        Active = true;
    }

    public Guid SalonId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public Guid ServiceId { get; private set; }
    public decimal BasePrice { get; private set; }
    public decimal? EffectivePrice { get; private set; }
    public int DurationMinutes { get; private set; }
    public bool Active { get; private set; }

    public void UpdatePrice(decimal newPrice)
    {
        if (newPrice <= 0) throw new ArgumentException("Price must be positive", nameof(newPrice));
        EffectivePrice = newPrice;
        SetUpdatedAt();
    }

    public void SetActive(bool active)
    {
        Active = active;
        SetUpdatedAt();
    }
}
