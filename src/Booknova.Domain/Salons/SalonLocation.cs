using Booknova.Domain.Salons.ValueObjects;
using Booknova.SharedKernel;

namespace Booknova.Domain.Salons;

public class SalonLocation : TenantEntity
{
    public Guid SalonId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public Address Address { get; private set; } = null!;
    public bool IsMainLocation { get; private set; }
    public decimal? Latitude { get; private set; }
    public decimal? Longitude { get; private set; }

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

    public void SetCoordinates(decimal? latitude, decimal? longitude)
    {
        if (latitude is < -90 or > 90)
            throw new ArgumentOutOfRangeException(nameof(latitude), "Latitude must be between -90 and 90.");
        if (longitude is < -180 or > 180)
            throw new ArgumentOutOfRangeException(nameof(longitude), "Longitude must be between -180 and 180.");

        Latitude = latitude;
        Longitude = longitude;
        SetUpdatedAt();
    }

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
