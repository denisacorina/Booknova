namespace Booknova.BookingService.Domain;

public sealed class Booking
{
    private readonly List<BookingSlot> _slots = [];

    private Booking() { }

    public Booking(
        Guid tenantId,
        Guid salonId,
        Guid locationId,
        Guid employeeId,
        Guid clientId,
        DateTime startsAtUtc,
        DateTime endsAtUtc,
        decimal totalAmount,
        string currency,
        string? notes,
        decimal advancePaymentAmount,
        Guid? clientPackageId,
        BookingSource source)
    {
        if (endsAtUtc <= startsAtUtc)
            throw new ArgumentException("End must be after start.", nameof(endsAtUtc));
        if (totalAmount < 0)
            throw new ArgumentOutOfRangeException(nameof(totalAmount));
        if (advancePaymentAmount < 0 || advancePaymentAmount > totalAmount)
            throw new ArgumentOutOfRangeException(nameof(advancePaymentAmount));

        Id = Guid.NewGuid();
        TenantId = tenantId;
        SalonId = salonId;
        LocationId = locationId;
        EmployeeId = employeeId;
        ClientId = clientId;
        StartsAtUtc = NormalizeUtc(startsAtUtc);
        EndsAtUtc = NormalizeUtc(endsAtUtc);
        TotalAmount = totalAmount;
        Currency = currency.ToUpperInvariant();
        Notes = notes;
        AdvancePaymentRequired = advancePaymentAmount > 0;
        AdvancePaymentAmount = advancePaymentAmount;
        AdvancePaymentStatus = AdvancePaymentRequired ? PaymentStatus.Pending : PaymentStatus.NotRequired;
        ClientPackageId = clientPackageId;
        Source = source;
        Status = BookingStatus.Pending;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid SalonId { get; private set; }
    public Guid LocationId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public Guid ClientId { get; private set; }
    public DateTime StartsAtUtc { get; private set; }
    public DateTime EndsAtUtc { get; private set; }
    public BookingStatus Status { get; private set; }
    public decimal TotalAmount { get; private set; }
    public string Currency { get; private set; } = "RON";
    public bool AdvancePaymentRequired { get; private set; }
    public decimal AdvancePaymentAmount { get; private set; }
    public PaymentStatus AdvancePaymentStatus { get; private set; }
    public string? Notes { get; private set; }
    public DateTime? ConfirmedAtUtc { get; private set; }
    public DateTime? StartedAtUtc { get; private set; }
    public DateTime? AdvancePaymentReceivedAtUtc { get; private set; }
    public DateTime? CancelledAtUtc { get; private set; }
    public string? CancellationReason { get; private set; }
    public Guid? ClientPackageId { get; private set; }
    public BookingSource Source { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? UpdatedAtUtc { get; private set; }
    public IReadOnlyList<BookingSlot> Slots => _slots;

    public void AddSlot(Guid serviceId, Guid employeeId, DateTime startsAtUtc, DateTime endsAtUtc, decimal amount, string currency) =>
        _slots.Add(new BookingSlot(Id, TenantId, serviceId, employeeId, startsAtUtc, endsAtUtc, amount, currency));

    public void Confirm()
    {
        if (Status != BookingStatus.Pending)
            throw new InvalidOperationException($"Cannot confirm a booking with status {Status}.");
        Status = BookingStatus.Confirmed;
        ConfirmedAtUtc = DateTime.UtcNow;
        Touch();
    }

    public void Cancel(string reason)
    {
        if (Status is BookingStatus.Cancelled or BookingStatus.Completed)
            throw new InvalidOperationException($"Cannot cancel a booking with status {Status}.");
        Status = BookingStatus.Cancelled;
        CancellationReason = reason;
        CancelledAtUtc = DateTime.UtcNow;
        Touch();
    }

    public void Reschedule(Guid employeeId, DateTime startsAtUtc, DateTime endsAtUtc)
    {
        if (Status is BookingStatus.Cancelled or BookingStatus.Completed)
            throw new InvalidOperationException($"Cannot reschedule a booking with status {Status}.");
        if (endsAtUtc <= startsAtUtc)
            throw new ArgumentException("End must be after start.");

        EmployeeId = employeeId;
        StartsAtUtc = NormalizeUtc(startsAtUtc);
        EndsAtUtc = NormalizeUtc(endsAtUtc);
        var slotStart = StartsAtUtc;
        foreach (var slot in _slots.OrderBy(slot => slot.StartsAtUtc))
        {
            var duration = slot.EndsAtUtc - slot.StartsAtUtc;
            slot.Reschedule(employeeId, slotStart, slotStart.Add(duration));
            slotStart = slotStart.Add(duration);
        }
        Touch();
    }

    public void Reprice(IReadOnlyDictionary<Guid, (decimal Amount, string Currency)> prices)
    {
        foreach (var slot in _slots)
        {
            if (prices.TryGetValue(slot.ServiceId, out var price))
                slot.Reprice(price.Amount, price.Currency);
        }

        if (_slots.Count > 0)
        {
            Currency = _slots[0].Currency;
            TotalAmount = _slots.Sum(slot => slot.Amount);
        }
        Touch();
    }

    public void Start()
    {
        if (Status != BookingStatus.Confirmed)
            throw new InvalidOperationException($"Cannot start a booking with status {Status}.");
        Status = BookingStatus.InProgress;
        StartedAtUtc = DateTime.UtcNow;
        Touch();
    }

    public void Complete()
    {
        if (Status is not (BookingStatus.Confirmed or BookingStatus.InProgress))
            throw new InvalidOperationException($"Cannot complete a booking with status {Status}.");
        Status = BookingStatus.Completed;
        Touch();
    }

    public void MarkNoShow()
    {
        if (Status != BookingStatus.Confirmed)
            throw new InvalidOperationException($"Cannot mark no-show for booking with status {Status}.");
        Status = BookingStatus.NoShow;
        Touch();
    }

    public void MarkAdvancePaid()
    {
        if (AdvancePaymentStatus == PaymentStatus.NotRequired)
            throw new InvalidOperationException("This booking does not require an advance payment.");
        AdvancePaymentStatus = PaymentStatus.Received;
        AdvancePaymentReceivedAtUtc = DateTime.UtcNow;
        Touch();
    }

    private void Touch() => UpdatedAtUtc = DateTime.UtcNow;

    private static DateTime NormalizeUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}

public sealed class BookingSlot
{
    private BookingSlot() { }

    internal BookingSlot(Guid bookingId, Guid tenantId, Guid serviceId, Guid employeeId, DateTime startsAtUtc, DateTime endsAtUtc, decimal amount, string currency)
    {
        Id = Guid.NewGuid();
        BookingId = bookingId;
        TenantId = tenantId;
        ServiceId = serviceId;
        EmployeeId = employeeId;
        StartsAtUtc = startsAtUtc;
        EndsAtUtc = endsAtUtc;
        Amount = amount;
        Currency = currency.ToUpperInvariant();
    }

    public Guid Id { get; private set; }
    public Guid BookingId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid ServiceId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public DateTime StartsAtUtc { get; private set; }
    public DateTime EndsAtUtc { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = "RON";

    internal void Reschedule(Guid employeeId, DateTime startsAtUtc, DateTime endsAtUtc)
    {
        EmployeeId = employeeId;
        StartsAtUtc = startsAtUtc;
        EndsAtUtc = endsAtUtc;
    }

    internal void Reprice(decimal amount, string currency)
    {
        Amount = amount;
        Currency = currency.ToUpperInvariant();
    }
}
