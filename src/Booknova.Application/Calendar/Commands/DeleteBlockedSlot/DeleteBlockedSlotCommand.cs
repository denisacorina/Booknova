using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Calendar.Commands.DeleteBlockedSlot;

public sealed record DeleteBlockedSlotCommand(Guid Id) : IRequest<Result>;
