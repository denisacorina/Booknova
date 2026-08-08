using Ardalis.Result;
using Booknova.Domain.Bookings.ValueObjects;
using MediatR;

namespace Booknova.Application.Bookings.Queries.GetAvailableSlots;

public sealed record GetAvailableSlotsQuery(
    Guid EmployeeId,
    Guid? ServiceId,
    IList<Guid>? ServiceIds,
    Guid? LocationId,
    DateOnly Date) : IRequest<Result<IList<TimeSlot>>>;
