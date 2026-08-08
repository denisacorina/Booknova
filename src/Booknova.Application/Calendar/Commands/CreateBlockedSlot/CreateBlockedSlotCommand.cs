using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Calendar.Commands.CreateBlockedSlot;

public sealed record CreateBlockedSlotCommand(
    Guid SalonId,
    Guid? EmployeeId,
    DateTime StartsAt,
    DateTime EndsAt,
    string? Reason) : IRequest<Result<BlockedSlotDto>>;

public sealed record BlockedSlotDto(
    Guid Id,
    Guid SalonId,
    Guid? EmployeeId,
    DateTime StartsAt,
    DateTime EndsAt,
    string? Reason);
