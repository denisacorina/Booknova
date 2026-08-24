namespace Booknova.BookingService.Application;

public sealed record CreateBookingRequest(
    Guid SalonId,
    Guid LocationId,
    Guid? EmployeeId,
    Guid ClientId,
    Guid? ServiceId,
    IList<Guid>? ServiceIds,
    DateTime StartsAt,
    string? Notes,
    Guid? OfferId = null,
    Guid? ClientPackageId = null,
    string? Source = null);

public sealed record RescheduleBookingRequest(Guid EmployeeId, DateTime StartsAt, DateTime EndsAt);
public sealed record UpdateBookingStatusRequest(string Status);
public sealed record CompleteBookingWithNoteRequest(string? StylistNote);
public sealed record CreatedBookingResponse(Guid Id);
public sealed record AvailableSlotResponse(DateTime Start, DateTime End, DurationResponse Duration);
public sealed record DurationResponse(int Minutes);
public sealed record BookingSummaryResponse(
    Guid Id,
    Guid SalonId,
    Guid EmployeeId,
    IList<Guid> ServiceIds,
    string ClientName,
    string ServiceName,
    string EmployeeName,
    DateTime StartsAt,
    DateTime EndsAt,
    string Status,
    decimal TotalAmount,
    bool AdvancePaymentRequired,
    decimal AdvancePaymentAmount,
    string AdvancePaymentStatus);
public sealed record BookingPageResponse(
    IList<BookingSummaryResponse> Items,
    int TotalCount,
    int Page,
    int PageSize)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}
