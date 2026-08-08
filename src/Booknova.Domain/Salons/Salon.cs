using Booknova.Domain.Salons.Events;
using Booknova.Domain.Salons.ValueObjects;
using Booknova.Domain.Shared.ValueObjects;
using Booknova.SharedKernel;

namespace Booknova.Domain.Salons;

public class Salon : TenantAggregateRoot
{
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public PhoneNumber? Phone { get; private set; }
    public string? ContactEmail { get; private set; }
    public string? Website { get; private set; }
    public string? LogoUrl { get; private set; }
    public bool IsActive { get; private set; } = true;
    public bool RequiresAdvancePayment { get; private set; }
    public decimal AdvancePaymentAmount { get; private set; }
    public string TimeZoneId { get; private set; } = "UTC";

    private readonly List<SalonLocation> _locations = [];
    public IReadOnlyList<SalonLocation> Locations => _locations.AsReadOnly();

    protected Salon() { }

    public Salon(Guid tenantId, string name) : base(tenantId)
    {
        Name = name;
        AddDomainEvent(new SalonCreated(Id, tenantId, name));
    }

    public void Update(string name, string? description, string? website)
    {
        Name = name;
        Description = description;
        Website = website;
        SetUpdatedAt();
        AddDomainEvent(new SalonUpdated(Id, TenantId));
    }

    public void SetContact(PhoneNumber? phone, string? email, string? logoUrl)
    {
        Phone = phone;
        ContactEmail = email;
        LogoUrl = logoUrl;
        SetUpdatedAt();
    }

    public void SetTimeZone(string ianaTimeZoneId)
    {
        if (string.IsNullOrWhiteSpace(ianaTimeZoneId)) throw new ArgumentException("TimeZone ID cannot be empty.", nameof(ianaTimeZoneId));
        TimeZoneId = ianaTimeZoneId;
        SetUpdatedAt();
    }

    public void SetAdvancePaymentPolicy(bool required, decimal amount)
    {
        if (amount < 0) throw new ArgumentException("Advance payment amount cannot be negative.", nameof(amount));
        if (required && amount <= 0) throw new ArgumentException("Advance payment amount is required when advance payment is enabled.", nameof(amount));

        RequiresAdvancePayment = required;
        AdvancePaymentAmount = required ? amount : 0;
        SetUpdatedAt();
    }

    public SalonLocation AddLocation(string name, Address address)
    {
        var location = new SalonLocation(Id, TenantId, name, address);
        if (_locations.Count == 0) location.MarkAsMain();
        _locations.Add(location);
        return location;
    }

    public void Deactivate() { IsActive = false; SetUpdatedAt(); }
    public void Activate() { IsActive = true; SetUpdatedAt(); }
}
