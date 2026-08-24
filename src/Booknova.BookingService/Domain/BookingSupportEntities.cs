namespace Booknova.BookingService.Domain;

public sealed class TemporaryHold
{
    private TemporaryHold() { }

    public TemporaryHold(Guid tenantId, Guid employeeId, Guid serviceId, DateTime startsAtUtc, DateTime endsAtUtc, string sessionKey, int holdMinutes)
    {
        Id = Guid.NewGuid();
        TenantId = tenantId;
        EmployeeId = employeeId;
        ServiceId = serviceId;
        StartsAtUtc = startsAtUtc;
        EndsAtUtc = endsAtUtc;
        SessionKey = sessionKey;
        ExpiresAtUtc = DateTime.UtcNow.AddMinutes(holdMinutes > 0 ? holdMinutes : 10);
    }

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public Guid ServiceId { get; private set; }
    public DateTime StartsAtUtc { get; private set; }
    public DateTime EndsAtUtc { get; private set; }
    public string SessionKey { get; private set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; private set; }
}

public sealed class PackageReservation
{
    private PackageReservation() { }

    public PackageReservation(Guid tenantId, Guid packageId, Guid bookingId, DateOnly date)
    {
        Id = Guid.NewGuid();
        TenantId = tenantId;
        PackageId = packageId;
        BookingId = bookingId;
        BookingDate = date;
        Status = PackageReservationStatus.Reserved;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid PackageId { get; private set; }
    public Guid BookingId { get; private set; }
    public DateOnly BookingDate { get; private set; }
    public PackageReservationStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    public void Release() => Status = PackageReservationStatus.Released;
    public void Consume() => Status = PackageReservationStatus.Consumed;
}
