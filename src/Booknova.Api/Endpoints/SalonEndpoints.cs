using System.Linq;
using Booknova.Application.Salons.Commands.CreateSalon;
using Booknova.Application.Salons.Commands.UpdateSalon;
using Booknova.Application.Salons.Queries.GetSalonProfile;
using Booknova.Application.Salons.Queries.GetSalons;
using Booknova.Application.Common.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Booknova.Api.Endpoints;

public static class SalonEndpoints
{
    public static WebApplication MapSalonEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/salons")
            .WithTags("Salons")
            .RequireAuthorization();

        group.MapGet("/", async (ISender sender) =>
        {
            var result = await sender.Send(new GetSalonsQuery());
            return result.ToHttpResult();
        })
        .WithName("GetSalons");

        group.MapGet("/search", async (
            [FromQuery] Guid? serviceId,
            [FromQuery] string? bbox,
            IEmployeeServiceOfferRepository offersRepo,
            ISalonRepository salons) =>
        {
            if (!serviceId.HasValue) return Results.BadRequest("serviceId is required");

            var salonsWith = await offersRepo.GetSalonsWithServiceAsync(serviceId.Value);

            // For now, ignore bbox filtering; UI can filter client-side by coordinates if provided.
            var list = salonsWith.Select(s => new
            {
                id = s.Id,
                name = s.Name,
                locations = s.Locations.Select(l => new { l.Id, l.Latitude, l.Longitude }),
            });

            return Results.Ok(list);
        })
        .WithName("SearchSalonsByService");

        group.MapPost("/", async (CreateSalonCommand command, ISender sender) =>
        {
            var result = await sender.Send(command);
            return result.Status == Ardalis.Result.ResultStatus.Ok
                ? Results.Created($"/api/salons/{result.Value}", new { id = result.Value })
                : result.ToHttpResult();
        })
        .WithName("CreateSalon");

        group.MapGet("/{id:guid}", async (Guid id, ISender sender) =>
        {
            var result = await sender.Send(new GetSalonProfileQuery(id));
            return result.ToHttpResult();
        })
        .WithName("GetSalonProfile");

        group.MapGet("/{id:guid}/offers", async (
            Guid id,
            [FromQuery] Guid? serviceId,
            IEmployeeServiceOfferRepository offersRepo,
            IEmployeeRepository employees,
            IServiceRepository services,
            IServiceCategoryRepository categories) =>
        {
            var offers = await offersRepo.GetOffersForSalonAsync(id, serviceId);
            var employeesById = (await employees.GetBySalonAsync(id)).ToDictionary(x => x.Id);
            var servicesById = (await services.GetBySalonAsync(id)).ToDictionary(x => x.Id);
            var categoriesById = (await categories.ListAsync()).ToDictionary(x => x.Id, x => x.Name);

            var dto = offers.Select(o =>
            {
                employeesById.TryGetValue(o.EmployeeId, out var employee);
                servicesById.TryGetValue(o.ServiceId, out var service);
                var categoryName = service is not null && categoriesById.TryGetValue(service.CategoryId, out var cn) ? cn : string.Empty;

                return new
                {
                    id = o.Id,
                    employeeId = o.EmployeeId,
                    employeeName = employee?.FullName ?? "Employee",
                    serviceId = o.ServiceId,
                    serviceName = service?.Name ?? "Service",
                    category = categoryName,
                    basePrice = o.BasePrice,
                    effectivePrice = o.EffectivePrice ?? o.BasePrice,
                    durationMinutes = o.DurationMinutes,
                    active = o.Active
                };
            });

            return Results.Ok(dto);
        })
        .WithName("GetSalonOffers");

        group.MapPatch("/{id:guid}", async (Guid id, UpdateSalonRequest body, ISender sender) =>
        {
            var result = await sender.Send(new UpdateSalonCommand(
                id, body.Name, body.Description, body.Website, body.ContactEmail, body.Phone,
                body.RequiresAdvancePayment, body.AdvancePaymentAmount));
            return result.ToHttpResult();
        })
        .WithName("UpdateSalon");

        group.MapPatch("/{id:guid}/locations/{locationId:guid}/coordinates", async (
            Guid id,
            Guid locationId,
            UpdateLocationCoordinatesRequest body,
            ISalonRepository salons,
            IUnitOfWork uow) =>
        {
            var salon = await salons.GetWithLocationsAsync(id);
            if (salon is null) return Results.NotFound("Salon not found");
            var location = salon.Locations.FirstOrDefault(l => l.Id == locationId);
            if (location is null) return Results.NotFound("Location not found");
            location.SetCoordinates(body.Latitude, body.Longitude);
            salons.Update(salon);
            await uow.SaveChangesAsync();
            return Results.NoContent();
        })
        .WithName("UpdateLocationCoordinates");

        // ── Employee-service offer CRUD ──────────────────────────────────────

        group.MapPost("/{id:guid}/offers", async (
            Guid id,
            CreateOfferRequest body,
            ICurrentTenantService tenant,
            IEmployeeServiceOfferRepository offersRepo,
            IUnitOfWork uow,
            CancellationToken ct) =>
        {
            var tid = tenant.GetTenantIdOrThrow();
            var offer = new Booknova.Domain.Services.EmployeeServiceOffer(tid, id, body.EmployeeId, body.ServiceId, body.BasePrice, body.DurationMinutes);
            await offersRepo.AddAsync(offer, ct);
            await uow.SaveChangesAsync(ct);
            return Results.Created($"/api/salons/{id}/offers/{offer.Id}", new SalonOfferResponseDto(offer.Id, offer.EmployeeId, offer.ServiceId, offer.BasePrice, offer.EffectivePrice ?? offer.BasePrice, offer.DurationMinutes, offer.Active));
        })
        .WithName("CreateSalonOffer");

        group.MapPatch("/{id:guid}/offers/{offerId:guid}", async (
            Guid id,
            Guid offerId,
            UpdateOfferRequest body,
            IEmployeeServiceOfferRepository offersRepo,
            IUnitOfWork uow,
            CancellationToken ct) =>
        {
            var offer = await offersRepo.GetByIdAsync(offerId, ct);
            if (offer is null || offer.SalonId != id) return Results.NotFound();
            if (body.EffectivePrice.HasValue) offer.UpdatePrice(body.EffectivePrice.Value);
            offersRepo.Update(offer);
            await uow.SaveChangesAsync(ct);
            return Results.Ok(new SalonOfferResponseDto(offer.Id, offer.EmployeeId, offer.ServiceId, offer.BasePrice, offer.EffectivePrice ?? offer.BasePrice, offer.DurationMinutes, offer.Active));
        })
        .WithName("UpdateSalonOffer");

        group.MapDelete("/{id:guid}/offers/{offerId:guid}", async (
            Guid id,
            Guid offerId,
            IEmployeeServiceOfferRepository offersRepo,
            IUnitOfWork uow,
            CancellationToken ct) =>
        {
            var offer = await offersRepo.GetByIdAsync(offerId, ct);
            if (offer is null || offer.SalonId != id) return Results.NotFound();
            offersRepo.Delete(offer);
            await uow.SaveChangesAsync(ct);
            return Results.NoContent();
        })
        .WithName("DeleteSalonOffer");

        // ── Working hours ────────────────────────────────────────────────────

        group.MapPut("/{id:guid}/locations/{locationId:guid}/working-hours", async (
            Guid id,
            Guid locationId,
            IList<SetWorkingHoursEntry> body,
            ISalonRepository salons,
            IUnitOfWork uow,
            CancellationToken ct) =>
        {
            var salon = await salons.GetWithLocationsAsync(id, ct);
            if (salon is null) return Results.NotFound("Salon not found");
            var location = salon.Locations.FirstOrDefault(l => l.Id == locationId);
            if (location is null) return Results.NotFound("Location not found");

            foreach (var entry in body)
            {
                if (!entry.IsOpen)
                    location.CloseDay(entry.Day);
                else
                    location.SetWorkingHours(entry.Day, entry.OpensAt, entry.ClosesAt);
            }

            salons.Update(salon);
            await uow.SaveChangesAsync(ct);
            return Results.NoContent();
        })
        .WithName("SetLocationWorkingHours")
        .RequireAuthorization();

        return app;
    }
}

public sealed record UpdateSalonRequest(
    string Name,
    string? Description,
    string? Website,
    string? ContactEmail,
    string? Phone,
    bool RequiresAdvancePayment = false,
    decimal AdvancePaymentAmount = 0);

public sealed record UpdateLocationCoordinatesRequest(decimal? Latitude, decimal? Longitude);
public sealed record SetWorkingHoursEntry(DayOfWeek Day, bool IsOpen, TimeOnly OpensAt, TimeOnly ClosesAt);

public sealed record CreateOfferRequest(Guid EmployeeId, Guid ServiceId, decimal BasePrice, int DurationMinutes);
public sealed record UpdateOfferRequest(decimal? EffectivePrice);
public sealed record SalonOfferResponseDto(Guid Id, Guid EmployeeId, Guid ServiceId, decimal BasePrice, decimal EffectivePrice, int DurationMinutes, bool Active);
