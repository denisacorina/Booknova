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
    string? Phone) : IRequest<Result<SalonProfileDto>>;
