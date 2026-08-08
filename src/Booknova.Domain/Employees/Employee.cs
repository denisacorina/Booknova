using Booknova.Domain.Employees.Events;
using Booknova.Domain.Employees.Enums;
using Booknova.Domain.Employees.ValueObjects;
using Booknova.Domain.Shared.ValueObjects;
using Booknova.SharedKernel;

namespace Booknova.Domain.Employees;

public class Employee : TenantAggregateRoot
{
    public Guid SalonId { get; private set; }
    public Guid? UserId { get; private set; }
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public string? Specialty { get; private set; }
    public string? AvatarUrl { get; private set; }
    public PhoneNumber? Phone { get; private set; }
    public Commission Commission { get; private set; } = Commission.Default;
    public EmployeeType EmployeeType { get; private set; } = EmployeeType.Employed;
    public bool IsActive { get; private set; } = true;
    public bool? RequiresAdvancePaymentOverride { get; private set; }
    public decimal? AdvancePaymentAmount { get; private set; }

    private readonly List<EmployeeSchedule> _schedules = [];
    public IReadOnlyList<EmployeeSchedule> Schedules => _schedules.AsReadOnly();

    private readonly List<Holiday> _holidays = [];
    public IReadOnlyList<Holiday> Holidays => _holidays.AsReadOnly();

    public string FullName => $"{FirstName} {LastName}";

    protected Employee() { }

    public Employee(Guid tenantId, Guid salonId, string firstName, string lastName) : base(tenantId)
    {
        SalonId = salonId;
        FirstName = firstName;
        LastName = lastName;
        AddDomainEvent(new EmployeeAdded(Id, tenantId, salonId, firstName, lastName));
    }

    public void LinkUser(Guid userId) => UserId = userId;

    public void Update(string firstName, string lastName, PhoneNumber? phone, string? avatarUrl, string? specialty = null)
    {
        FirstName = firstName;
        LastName = lastName;
        Phone = phone;
        AvatarUrl = avatarUrl;
        Specialty = specialty;
        SetUpdatedAt();
    }

    public void SetCommission(Commission commission)
    {
        Commission = commission;
        SetUpdatedAt();
    }

    public void SetEmployeeType(EmployeeType employeeType)
    {
        EmployeeType = employeeType;
        SetUpdatedAt();
    }

    public void UseSalonAdvancePaymentPolicy()
    {
        RequiresAdvancePaymentOverride = null;
        AdvancePaymentAmount = null;
        SetUpdatedAt();
    }

    public void SetAdvancePaymentPolicy(bool required, decimal amount)
    {
        if (amount < 0) throw new ArgumentException("Advance payment amount cannot be negative.", nameof(amount));
        if (required && amount <= 0) throw new ArgumentException("Advance payment amount is required when advance payment is enabled.", nameof(amount));

        RequiresAdvancePaymentOverride = required;
        AdvancePaymentAmount = required ? amount : 0;
        SetUpdatedAt();
    }

    public void Deactivate() { IsActive = false; SetUpdatedAt(); }
    public void Activate() { IsActive = true; SetUpdatedAt(); }

    public EmployeeSchedule SetSchedule(Guid locationId, DayOfWeek day, TimeOnly start, TimeOnly end)
    {
        var existing = _schedules.FirstOrDefault(s => s.LocationId == locationId && s.Day == day);
        if (existing is not null) _schedules.Remove(existing);
        var schedule = new EmployeeSchedule(Id, TenantId, locationId, day, start, end);
        _schedules.Add(schedule);
        AddDomainEvent(new ScheduleUpdated(Id, TenantId));
        return schedule;
    }

    public void ClearSchedule(Guid locationId, DayOfWeek day)
    {
        var existing = _schedules.FirstOrDefault(s => s.LocationId == locationId && s.Day == day);
        if (existing is not null)
        {
            _schedules.Remove(existing);
            AddDomainEvent(new ScheduleUpdated(Id, TenantId));
        }
    }

    public Holiday AddHoliday(DateOnly date, string? note)
    {
        var holiday = new Holiday(Id, TenantId, date, note);
        _holidays.Add(holiday);
        return holiday;
    }

    public void RemoveHoliday(Guid holidayId)
    {
        var h = _holidays.FirstOrDefault(h => h.Id == holidayId);
        if (h is not null) _holidays.Remove(h);
    }

    public bool IsAvailableOn(DateOnly date) =>
        IsActive && !_holidays.Any(h => h.Date == date);
}
