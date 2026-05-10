using Booknova.SharedKernel;

namespace Booknova.Domain.Services;

public class ServiceCategory : TenantEntity
{
    public Guid SalonId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? ColorHex { get; private set; }
    public int SortOrder { get; private set; }

    protected ServiceCategory() { }

    public ServiceCategory(Guid tenantId, Guid salonId, string name, string? colorHex = null)
        : base(tenantId)
    {
        SalonId = salonId;
        Name = name;
        ColorHex = colorHex;
    }

    public void Update(string name, string? colorHex, int sortOrder)
    {
        Name = name;
        ColorHex = colorHex;
        SortOrder = sortOrder;
        SetUpdatedAt();
    }
}
