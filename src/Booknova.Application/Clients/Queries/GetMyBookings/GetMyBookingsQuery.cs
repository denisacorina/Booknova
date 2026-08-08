using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Clients.Queries.GetMyBookings;

public sealed record GetMyBookingsQuery : IRequest<Result<IList<MyBookingDto>>>;

public sealed record MyBookingDto(
    Guid Id,
    string ServiceName,
    string EmployeeName,
    string SalonName,
    DateTime StartsAt,
    DateTime EndsAt,
    string Status,
    decimal TotalAmount,
    bool AdvancePaymentRequired = false,
    decimal AdvancePaymentAmount = 0,
    Guid? EmployeeId = null,
    Guid? LocationId = null,
    IList<Guid>? ServiceIds = null,
    string? LocationCity = null);
