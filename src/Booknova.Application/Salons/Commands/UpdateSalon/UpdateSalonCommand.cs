using Ardalis.Result;
using MediatR;
using Booknova.Application.Salons.Queries.GetSalonProfile;

namespace Booknova.Application.Salons.Commands.UpdateSalon;

public sealed record UpdateSalonCommand(
    Guid SalonId,
    string Name,
    string? Description,
    string? Website,
    string? ContactEmail,
    string? Phone,
    bool RequiresAdvancePayment = false,
    decimal AdvancePaymentAmount = 0) : IRequest<Result<SalonProfileDto>>;
