using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Clients.Queries.GetClientBookings;

public sealed record GetClientBookingsQuery(Guid ClientId) : IRequest<Result<IList<ClientBookingDto>>>;

public sealed record ClientBookingDto(
    Guid Id,
    string ServiceName,
    string EmployeeName,
    DateTime StartsAt,
    DateTime EndsAt,
    string Status,
    decimal TotalAmount,
    bool AdvancePaymentRequired = false,
    decimal AdvancePaymentAmount = 0);
