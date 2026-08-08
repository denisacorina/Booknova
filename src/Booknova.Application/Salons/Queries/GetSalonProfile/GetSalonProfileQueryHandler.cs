using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Salons.Queries.GetSalonProfile;

public sealed class GetSalonProfileQueryHandler(ISalonRepository salonRepository)
    : IRequestHandler<GetSalonProfileQuery, Result<SalonProfileDto>>
{
    public async Task<Result<SalonProfileDto>> Handle(GetSalonProfileQuery request, CancellationToken ct)
    {
        var salon = await salonRepository.GetWithLocationsAsync(request.SalonId, ct);
        if (salon is null) return Result.NotFound("Salon not found");

        return Result.Success(new SalonProfileDto(
            salon.Id,
            salon.Name,
            salon.Description,
            salon.Website,
            salon.ContactEmail,
            salon.Phone?.Value,
            salon.IsActive,
            salon.Locations.Select(l => new SalonLocationDto(
                l.Id,
                l.Name,
                l.IsMainLocation,
                l.Address.City,
                l.Address.Country,
                l.Latitude,
                l.Longitude,
                l.WorkingHours.Select(wh => new WorkingHoursDto(
                    wh.Day,
                    wh.IsOpen,
                    wh.OpensAt,
                    wh.ClosesAt)).OrderBy(wh => wh.Day).ToList())).ToList(),
            salon.RequiresAdvancePayment,
            salon.AdvancePaymentAmount));
    }
}
