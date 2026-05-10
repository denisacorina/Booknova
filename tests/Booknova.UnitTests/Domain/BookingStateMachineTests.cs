using Booknova.Domain.Bookings;
using Booknova.Domain.Bookings.Enums;
using Booknova.Domain.Bookings.ValueObjects;
using Booknova.Domain.Shared.ValueObjects;

namespace Booknova.UnitTests.Domain;

public class BookingStateMachineTests
{
    private static readonly Guid TenantId   = Guid.NewGuid();
    private static readonly Guid SalonId    = Guid.NewGuid();
    private static readonly Guid LocationId = Guid.NewGuid();
    private static readonly Guid EmployeeId = Guid.NewGuid();
    private static readonly Guid ClientId   = Guid.NewGuid();

    private static Booking MakeBooking(DateTime? start = null)
    {
        var s = start ?? DateTime.UtcNow.AddHours(1);
        return new Booking(TenantId, SalonId, LocationId, EmployeeId, ClientId,
            new TimeSlot(s, s.AddHours(1)), new Money(50, "EUR"));
    }

    // ── Initial state ──────────────────────────────────────────────

    [Fact]
    public void NewBooking_HasPendingStatus()
    {
        var booking = MakeBooking();
        Assert.Equal(BookingStatus.Pending, booking.Status);
    }

    [Fact]
    public void NewBooking_RaisesDomainEvent()
    {
        var booking = MakeBooking();
        Assert.Single(booking.DomainEvents);
    }

    // ── Confirm ────────────────────────────────────────────────────

    [Fact]
    public void Confirm_FromPending_SetsConfirmed()
    {
        var booking = MakeBooking();
        booking.Confirm();
        Assert.Equal(BookingStatus.Confirmed, booking.Status);
        Assert.NotNull(booking.ConfirmedAt);
    }

    [Fact]
    public void Confirm_FromConfirmed_Throws()
    {
        var booking = MakeBooking();
        booking.Confirm();
        Assert.Throws<InvalidOperationException>(() => booking.Confirm());
    }

    [Fact]
    public void Confirm_FromCancelled_Throws()
    {
        var booking = MakeBooking();
        booking.Cancel("test");
        Assert.Throws<InvalidOperationException>(() => booking.Confirm());
    }

    // ── Complete ───────────────────────────────────────────────────

    [Fact]
    public void Complete_FromConfirmed_SetsCompleted()
    {
        var booking = MakeBooking();
        booking.Confirm();
        booking.Complete();
        Assert.Equal(BookingStatus.Completed, booking.Status);
    }

    [Fact]
    public void Complete_FromPending_Throws()
    {
        var booking = MakeBooking();
        Assert.Throws<InvalidOperationException>(() => booking.Complete());
    }

    // ── Cancel ─────────────────────────────────────────────────────

    [Fact]
    public void Cancel_FromPending_SetsCancelled()
    {
        var booking = MakeBooking();
        booking.Cancel("client request");
        Assert.Equal(BookingStatus.Cancelled, booking.Status);
        Assert.Equal("client request", booking.CancellationReason);
        Assert.NotNull(booking.CancelledAt);
    }

    [Fact]
    public void Cancel_FromConfirmed_SetsCancelled()
    {
        var booking = MakeBooking();
        booking.Confirm();
        booking.Cancel("no-show risk");
        Assert.Equal(BookingStatus.Cancelled, booking.Status);
    }

    [Fact]
    public void Cancel_FromCompleted_Throws()
    {
        var booking = MakeBooking();
        booking.Confirm();
        booking.Complete();
        Assert.Throws<InvalidOperationException>(() => booking.Cancel("too late"));
    }

    [Fact]
    public void Cancel_RaisesCancelledEvent()
    {
        var booking = MakeBooking();
        booking.Confirm();
        booking.ClearDomainEvents();
        booking.Cancel("reason");
        Assert.Single(booking.DomainEvents);
    }

    // ── No-show ────────────────────────────────────────────────────

    [Fact]
    public void MarkNoShow_FromConfirmed_SetsNoShow()
    {
        var booking = MakeBooking();
        booking.Confirm();
        booking.MarkNoShow();
        Assert.Equal(BookingStatus.NoShow, booking.Status);
    }

    [Fact]
    public void MarkNoShow_FromPending_Throws()
    {
        var booking = MakeBooking();
        Assert.Throws<InvalidOperationException>(() => booking.MarkNoShow());
    }

    // ── Reschedule ─────────────────────────────────────────────────

    [Fact]
    public void Reschedule_FromPending_UpdatesTimeSlot()
    {
        var booking   = MakeBooking();
        var newStart  = DateTime.UtcNow.AddDays(1);
        var newSlot   = new TimeSlot(newStart, newStart.AddHours(1));
        var newEmpId  = Guid.NewGuid();
        booking.Reschedule(newSlot, newEmpId);
        Assert.Equal(newSlot, booking.TimeSlot);
        Assert.Equal(newEmpId, booking.EmployeeId);
    }

    [Fact]
    public void Reschedule_FromCompleted_Throws()
    {
        var booking = MakeBooking();
        booking.Confirm();
        booking.Complete();
        Assert.Throws<InvalidOperationException>(
            () => booking.Reschedule(
                new TimeSlot(DateTime.UtcNow.AddDays(1), DateTime.UtcNow.AddDays(1).AddHours(1)),
                Guid.NewGuid()));
    }
}
