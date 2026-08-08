using Ardalis.Result;
using Booknova.Application.Calendar.Commands.CreateBlockedSlot;
using MediatR;

namespace Booknova.Application.Calendar.Queries.GetBlockedSlots;

public sealed record GetBlockedSlotsQuery(Guid SalonId, DateOnly Date) : IRequest<Result<IList<BlockedSlotDto>>>;
