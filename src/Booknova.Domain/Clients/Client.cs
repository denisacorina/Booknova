using Booknova.Domain.Clients.Enums;
using Booknova.Domain.Clients.Events;
using Booknova.Domain.Shared.ValueObjects;
using Booknova.SharedKernel;

namespace Booknova.Domain.Clients;

public class Client : TenantAggregateRoot
{
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public Email? Email { get; private set; }
    public PhoneNumber? Phone { get; private set; }
    public string? AvatarUrl { get; private set; }
    public VipLevel VipLevel { get; private set; } = VipLevel.Regular;
    public int NoShowCount { get; private set; }
    public bool IsBlacklisted { get; private set; }
    public string? BlacklistReason { get; private set; }
    public DateOnly? DateOfBirth { get; private set; }

    private readonly List<ClientNote> _notes = [];
    public IReadOnlyList<ClientNote> Notes => _notes.AsReadOnly();

    private readonly List<ClientPreference> _preferences = [];
    public IReadOnlyList<ClientPreference> Preferences => _preferences.AsReadOnly();

    public string FullName => $"{FirstName} {LastName}";

    protected Client() { }

    public Client(Guid tenantId, string firstName, string lastName, Email? email, PhoneNumber? phone)
        : base(tenantId)
    {
        FirstName = firstName;
        LastName = lastName;
        Email = email;
        Phone = phone;
        AddDomainEvent(new ClientCreated(Id, tenantId, firstName, lastName));
    }

    public void Update(string firstName, string lastName, Email? email, PhoneNumber? phone, DateOnly? dateOfBirth)
    {
        FirstName = firstName;
        LastName = lastName;
        Email = email;
        Phone = phone;
        DateOfBirth = dateOfBirth;
        SetUpdatedAt();
    }

    public void RecordNoShow() { NoShowCount++; SetUpdatedAt(); }

    public void SetVipLevel(VipLevel level)
    {
        VipLevel = level;
        SetUpdatedAt();
        AddDomainEvent(new ClientTagged(Id, TenantId, level.ToString()));
    }

    public void Blacklist(string reason)
    {
        IsBlacklisted = true;
        BlacklistReason = reason;
        SetUpdatedAt();
    }

    public void RemoveFromBlacklist() { IsBlacklisted = false; BlacklistReason = null; SetUpdatedAt(); }

    public ClientNote AddNote(Guid authorId, string content)
    {
        var note = new ClientNote(Id, TenantId, authorId, content);
        _notes.Add(note);
        return note;
    }

    public ClientPreference SetPreference(string key, string value)
    {
        var existing = _preferences.FirstOrDefault(p => p.Key == key);
        if (existing is not null)
        {
            existing.Update(value);
            return existing;
        }
        else
        {
            var preference = new ClientPreference(Id, TenantId, key, value);
            _preferences.Add(preference);
            return preference;
        }
    }
}
