using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Bookings.Queries.GetBookings;

public sealed record GetBookingsQuery(Guid SalonId, DateOnly Date, int Page = 1, int PageSize = 25)
    : IRequest<Result<PagedBookingsResult>>;

public sealed record PagedBookingsResult(IList<BookingDto> Items, int TotalCount, int Page, int PageSize)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
};

public sealed record BookingDto(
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
    bool AdvancePaymentRequired = false,
    decimal AdvancePaymentAmount = 0,
    string AdvancePaymentStatus = "NotRequired");
