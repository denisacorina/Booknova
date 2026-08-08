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
    IList<SalonLocationDto> Locations,
    bool RequiresAdvancePayment = false,
    decimal AdvancePaymentAmount = 0);

public sealed record SalonLocationDto(
    Guid Id,
    string Name,
    bool IsMainLocation,
    string? City,
    string? Country,
    decimal? Latitude,
    decimal? Longitude,
    IList<WorkingHoursDto> WorkingHours);

public sealed record WorkingHoursDto(
    DayOfWeek Day,
    bool IsOpen,
    TimeOnly OpensAt,
    TimeOnly ClosesAt);
