using Booknova.Domain.Services.Events;
using Booknova.Domain.Services.ValueObjects;
using Booknova.Domain.Shared.ValueObjects;
using Booknova.SharedKernel;

namespace Booknova.Domain.Services;

public class Service : TenantAggregateRoot
{
    public Guid SalonId { get; private set; }
    public Guid CategoryId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public Money Price { get; private set; } = null!;
    public Duration Duration { get; private set; } = null!;
    public Duration BufferTime { get; private set; } = Duration.Zero;
    public bool IsActive { get; private set; } = true;

    protected Service() { }

    public Service(Guid tenantId, Guid salonId, Guid categoryId, string name, Money price, Duration duration)
        : base(tenantId)
    {
        SalonId = salonId;
        CategoryId = categoryId;
        Name = name;
        Price = price;
        Duration = duration;
        AddDomainEvent(new ServiceCreated(Id, tenantId, salonId, name));
    }

    public void UpdatePrice(Money newPrice)
    {
        var oldPrice = Price;
        Price = newPrice;
        SetUpdatedAt();
        AddDomainEvent(new PriceChanged(Id, TenantId, oldPrice, newPrice));
    }

    public void Update(string name, string? description, Duration duration, Duration bufferTime)
    {
        Name = name;
        Description = description;
        Duration = duration;
        BufferTime = bufferTime;
        SetUpdatedAt();
    }

    public void Deactivate() { IsActive = false; SetUpdatedAt(); }
    public void Activate() { IsActive = true; SetUpdatedAt(); }

    public Duration TotalDuration => Duration.Add(BufferTime);
}
