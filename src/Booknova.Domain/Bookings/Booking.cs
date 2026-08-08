using Booknova.Domain.Bookings.Enums;
using Booknova.Domain.Bookings.Events;
using Booknova.Domain.Bookings.ValueObjects;
using Booknova.Domain.Shared.ValueObjects;
using Booknova.SharedKernel;

namespace Booknova.Domain.Bookings;

public class Booking : TenantAggregateRoot
{
    public Guid SalonId { get; private set; }
    public Guid LocationId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public Guid ClientId { get; private set; }
    public TimeSlot TimeSlot { get; private set; } = null!;
    public BookingStatus Status { get; private set; } = BookingStatus.Pending;
    public Money TotalPrice { get; private set; } = null!;
    public bool AdvancePaymentRequired { get; private set; }
    public decimal AdvancePaymentAmount { get; private set; }
    public PaymentStatus AdvancePaymentStatus { get; private set; } = PaymentStatus.NotRequired;
    public string? Notes { get; private set; }
    public DateTime? ConfirmedAt { get; private set; }
    public DateTime? StartedAt { get; private set; }
    public DateTime? AdvancePaymentReceivedAt { get; private set; }
    public DateTime? CancelledAt { get; private set; }
    public string? CancellationReason { get; private set; }
    public Guid? ClientPackageId { get; private set; }
    public BookingSource Source { get; private set; } = BookingSource.ClientPortal;

    private readonly List<BookingSlot> _slots = [];
    public IReadOnlyList<BookingSlot> Slots => _slots.AsReadOnly();

    protected Booking() { }

    public Booking(
        Guid tenantId, Guid salonId, Guid locationId,
        Guid employeeId, Guid clientId,
        TimeSlot timeSlot, Money totalPrice, string? notes = null,
        bool advancePaymentRequired = false, decimal advancePaymentAmount = 0,
        Guid? clientPackageId = null,
        BookingSource source = BookingSource.ClientPortal)
        : base(tenantId)
    {
        if (advancePaymentAmount < 0) throw new ArgumentException("Advance payment amount cannot be negative.", nameof(advancePaymentAmount));
        if (advancePaymentRequired && advancePaymentAmount <= 0) throw new ArgumentException("Advance payment amount is required when advance payment is enabled.", nameof(advancePaymentAmount));

        SalonId = salonId;
        LocationId = locationId;
        EmployeeId = employeeId;
        ClientId = clientId;
        TimeSlot = timeSlot;
        TotalPrice = totalPrice;
        AdvancePaymentRequired = advancePaymentRequired;
        AdvancePaymentAmount = advancePaymentRequired ? Math.Min(advancePaymentAmount, totalPrice.Amount) : 0;
        AdvancePaymentStatus = advancePaymentRequired ? PaymentStatus.Pending : PaymentStatus.NotRequired;
        Notes = notes;
        ClientPackageId = clientPackageId;
        Source = source;
        AddDomainEvent(new BookingCreated(Id, tenantId, employeeId, clientId, timeSlot));
    }

    public BookingSlot AddSlot(Guid serviceId, Guid employeeId, TimeSlot timeSlot, Money price)
    {
        var slot = new BookingSlot(Id, TenantId, serviceId, employeeId, timeSlot, price);
        _slots.Add(slot);
        return slot;
    }

    public void Confirm()
    {
        if (Status != BookingStatus.Pending)
            throw new InvalidOperationException($"Cannot confirm a booking with status {Status}");
        Status = BookingStatus.Confirmed;
        ConfirmedAt = DateTime.UtcNow;
        SetUpdatedAt();
    }

    public void Cancel(string reason)
    {
        if (Status is BookingStatus.Cancelled or BookingStatus.Completed)
            throw new InvalidOperationException($"Cannot cancel a booking with status {Status}");
        Status = BookingStatus.Cancelled;
        CancellationReason = reason;
        CancelledAt = DateTime.UtcNow;
        SetUpdatedAt();
        AddDomainEvent(new BookingCancelled(Id, TenantId, EmployeeId, ClientId, TimeSlot, reason));
    }

    public void Reschedule(TimeSlot newTimeSlot, Guid newEmployeeId)
    {
        if (Status is BookingStatus.Cancelled or BookingStatus.Completed)
            throw new InvalidOperationException($"Cannot reschedule a booking with status {Status}");
        var oldSlot = TimeSlot;
        TimeSlot = newTimeSlot;
        EmployeeId = newEmployeeId;
        var slotStart = newTimeSlot.Start;
        foreach (var slot in _slots.OrderBy(s => s.TimeSlot.Start))
        {
            var slotEnd = slotStart.AddMinutes(slot.TimeSlot.Duration.Minutes);
            slot.Reschedule(newEmployeeId, new TimeSlot(slotStart, slotEnd));
            slotStart = slotEnd;
        }
        SetUpdatedAt();
        AddDomainEvent(new BookingRescheduled(Id, TenantId, oldSlot, newTimeSlot));
    }

    public void MarkAdvancePaid()
    {
        if (AdvancePaymentStatus == PaymentStatus.NotRequired)
            throw new InvalidOperationException("This booking does not require an advance payment.");
        AdvancePaymentStatus = PaymentStatus.Received;
        AdvancePaymentReceivedAt = DateTime.UtcNow;
        SetUpdatedAt();
    }

    public void UpdatePrices(IReadOnlyDictionary<Guid, Money> serviceIdToNewPrice)
    {
        var total = new Money(0, TotalPrice.Currency);
        foreach (var slot in _slots)
        {
            if (serviceIdToNewPrice.TryGetValue(slot.ServiceId, out var newPrice))
                slot.Reprice(newPrice);
            total = total.Add(slot.Price);
        }
        TotalPrice = total;
        SetUpdatedAt();
    }

    public void Start()
    {
        if (Status != BookingStatus.Confirmed)
            throw new InvalidOperationException($"Cannot start a booking with status {Status}");
        Status = BookingStatus.InProgress;
        StartedAt = DateTime.UtcNow;
        SetUpdatedAt();
    }

    public void Complete()
    {
        if (Status is not (BookingStatus.Confirmed or BookingStatus.InProgress))
            throw new InvalidOperationException($"Cannot complete a booking with status {Status}");
        Status = BookingStatus.Completed;
        SetUpdatedAt();
    }

    public void MarkNoShow()
    {
        if (Status != BookingStatus.Confirmed)
            throw new InvalidOperationException($"Cannot mark no-show for booking with status {Status}");
        Status = BookingStatus.NoShow;
        SetUpdatedAt();
    }
}
