namespace Booknova.BookingService.Persistence;

public sealed class ClientProjection
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public bool IsBlacklisted { get; set; }
    public string? BlacklistReason { get; set; }
    public int NoShowCount { get; set; }
}

public sealed class BookingAutomationMarker
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid BookingId { get; set; }
    public string Kind { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
}

public sealed class SalonProjection
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool RequiresAdvancePayment { get; set; }
    public decimal AdvancePaymentAmount { get; set; }
}

public sealed class EmployeeProjection
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid SalonId { get; set; }
    public Guid? UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public bool? RequiresAdvancePaymentOverride { get; set; }
    public decimal? AdvancePaymentAmount { get; set; }
}

public sealed class EmployeeScheduleProjection
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid EmployeeId { get; set; }
    public Guid LocationId { get; set; }
    public DayOfWeek Day { get; set; }
    public TimeOnly StartsAt { get; set; }
    public TimeOnly EndsAt { get; set; }
}

public sealed class EmployeeBreakProjection
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid ScheduleId { get; set; }
    public TimeOnly StartsAt { get; set; }
    public TimeOnly EndsAt { get; set; }
}

public sealed class ServiceProjection
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid SalonId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal PriceAmount { get; set; }
    public string Currency { get; set; } = "RON";
    public int DurationMinutes { get; set; }
    public int BufferMinutes { get; set; }
    public bool IsActive { get; set; } = true;
    public int TotalDurationMinutes => DurationMinutes + BufferMinutes;
}

public sealed class EmployeeServiceOfferProjection
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid SalonId { get; set; }
    public Guid EmployeeId { get; set; }
    public Guid ServiceId { get; set; }
    public decimal BasePrice { get; set; }
    public decimal? EffectivePrice { get; set; }
    public int DurationMinutes { get; set; }
    public bool Active { get; set; }
}

public sealed class PromotionProjection
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid EmployeeId { get; set; }
    public Guid ServiceId { get; set; }
    public decimal DiscountPercent { get; set; }
    public DateTime StartsAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }
    public bool IsActive { get; set; }

    public bool AppliesAt(DateTime value) => IsActive && StartsAtUtc <= value && EndsAtUtc >= value;
}

public sealed class BlockedSlotProjection
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid SalonId { get; set; }
    public Guid? EmployeeId { get; set; }
    public DateTime StartsAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }
}

public sealed class ClientPackageProjection
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid ClientId { get; set; }
    public Guid SalonId { get; set; }
    public Guid ServiceId { get; set; }
    public int TotalSessions { get; set; }
    public int ReservedSessions { get; set; }
    public int ConsumedSessions { get; set; }
    public DateOnly ValidFrom { get; set; }
    public DateOnly ValidUntil { get; set; }
    public bool IsActive { get; set; }
    public int RemainingSessions => TotalSessions - ReservedSessions - ConsumedSessions;
}

public sealed class PackageFreezeProjection
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid PackageId { get; set; }
    public DateOnly StartsOn { get; set; }
    public DateOnly EndsOn { get; set; }
    public int DayCount { get; set; }
}
