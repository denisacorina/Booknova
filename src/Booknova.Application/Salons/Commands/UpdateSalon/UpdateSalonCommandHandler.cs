using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using Booknova.Application.Salons.Queries.GetSalonProfile;
using Booknova.Domain.Shared.ValueObjects;
using MediatR;

namespace Booknova.Application.Salons.Commands.UpdateSalon;

public sealed class UpdateSalonCommandHandler(
    ISalonRepository salonRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateSalonCommand, Result<SalonProfileDto>>
{
    public async Task<Result<SalonProfileDto>> Handle(UpdateSalonCommand request, CancellationToken ct)
    {
        var salon = await salonRepository.GetWithLocationsAsync(request.SalonId, ct);
        if (salon is null) return Result.NotFound("Salon not found");

        salon.Update(
            request.Name.Trim(),
            string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            string.IsNullOrWhiteSpace(request.Website) ? null : request.Website.Trim());

        var phone = string.IsNullOrWhiteSpace(request.Phone)
            ? null
            : new PhoneNumber(request.Phone.Trim());

        salon.SetContact(
            phone,
            string.IsNullOrWhiteSpace(request.ContactEmail) ? null : request.ContactEmail.Trim(),
            logoUrl: null);

        salon.SetAdvancePaymentPolicy(request.RequiresAdvancePayment, request.AdvancePaymentAmount);

        salonRepository.Update(salon);
        await unitOfWork.SaveChangesAsync(ct);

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
                    wh.Day, wh.IsOpen, wh.OpensAt, wh.ClosesAt))
                    .OrderBy(wh => wh.Day).ToList())).ToList(),
            salon.RequiresAdvancePayment,
            salon.AdvancePaymentAmount));
    }
}
