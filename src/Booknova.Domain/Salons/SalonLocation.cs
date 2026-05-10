using Booknova.Domain.Salons.ValueObjects;
using Booknova.SharedKernel;

namespace Booknova.Domain.Salons;

public class SalonLocation : TenantEntity
{
    public Guid SalonId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public Address Address { get; private set; } = null!;
    public bool IsMainLocation { get; private set; }

    private readonly List<WorkingHours> _workingHours = [];
    public IReadOnlyList<WorkingHours> WorkingHours => _workingHours.AsReadOnly();

    protected SalonLocation() { }

    internal SalonLocation(Guid salonId, Guid tenantId, string name, Address address)
        : base(tenantId)
    {
        SalonId = salonId;
        Name = name;
        Address = address;
    }

    public void MarkAsMain() => IsMainLocation = true;

    public void SetWorkingHours(DayOfWeek day, TimeOnly opens, TimeOnly closes)
    {
        var existing = _workingHours.FirstOrDefault(w => w.Day == day);
        if (existing is not null) _workingHours.Remove(existing);
        _workingHours.Add(new WorkingHours(Id, TenantId, day, opens, closes));
    }

    public void CloseDay(DayOfWeek day)
    {
        var hours = _workingHours.FirstOrDefault(w => w.Day == day);
        hours?.MarkClosed();
    }
}
