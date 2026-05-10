using Booknova.Domain.Shared.ValueObjects;
using Booknova.SharedKernel;

namespace Booknova.Domain.Services;

public class ServicePackage : TenantEntity
{
    public Guid SalonId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public Money Price { get; private set; } = null!;
    public bool IsActive { get; private set; } = true;

    private readonly List<Guid> _serviceIds = [];
    public IReadOnlyList<Guid> ServiceIds => _serviceIds.AsReadOnly();

    protected ServicePackage() { }

    public ServicePackage(Guid tenantId, Guid salonId, string name, Money price)
        : base(tenantId)
    {
        SalonId = salonId;
        Name = name;
        Price = price;
    }

    public void AddService(Guid serviceId)
    {
        if (!_serviceIds.Contains(serviceId)) _serviceIds.Add(serviceId);
    }

    public void RemoveService(Guid serviceId) => _serviceIds.Remove(serviceId);
    public void Deactivate() { IsActive = false; SetUpdatedAt(); }
}
