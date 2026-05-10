using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Salons.Queries.GetSalonProfile;

public sealed record GetSalonProfileQuery(Guid SalonId) : IRequest<Result<SalonProfileDto>>;

public sealed record SalonProfileDto(
    Guid Id,
    string Name,
    string? Description,
    string? Website,
    string? ContactEmail,
    string? Phone,
    bool IsActive,
    bool RequiresAdvancePayment = false,
    decimal AdvancePaymentAmount = 0);
