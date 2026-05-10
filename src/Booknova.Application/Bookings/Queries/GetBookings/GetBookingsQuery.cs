using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Bookings.Queries.GetBookings;

public sealed record GetBookingsQuery(Guid SalonId, DateOnly Date)
    : IRequest<Result<IList<BookingDto>>>;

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
    decimal AdvancePaymentAmount = 0);
