using System.Linq;
using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using Booknova.Application.Common.Settings;
using Booknova.Domain.Bookings;
using Booknova.Domain.Bookings.Enums;
using Booknova.Domain.Bookings.ValueObjects;
using Booknova.Domain.Notifications;
using MediatR;
using Microsoft.Extensions.Options;

namespace Booknova.Application.Bookings.Commands.CreateBooking;

public sealed class CreateBookingCommandHandler(
    IBookingRepository bookingRepository,
    IClientRepository clientRepository,
    IRepository<Domain.Services.Service> serviceRepository,
    IEmployeePromotionRepository employeePromotionRepository,
    IEmployeeRepository employeeRepository,
    IEmployeeServiceOfferRepository offerRepository,
    ISalonRepository salonRepository,
    ITemporaryHoldRepository temporaryHoldRepository,
    IClientPackageRepository clientPackageRepository,
    IRepository<Notification> notificationRepository,
    ICurrentTenantService currentTenant,
    ICurrentUserService currentUser,
    IOptions<BookingSettings> bookingSettings,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreateBookingCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateBookingCommand request, CancellationToken ct)
    {
        var tenantId = currentTenant.GetTenantIdOrThrow();
        var client = await clientRepository.GetByIdAsync(request.ClientId, ct);
        if (client is null) return Result.NotFound("Client not found");
        if (client.IsBlacklisted)
        {
            var reason = string.IsNullOrWhiteSpace(client.BlacklistReason)
                ? "This client is blacklisted"
                : $"This client is blacklisted: {client.BlacklistReason}";
            return Result.Conflict(reason);
        }

        Domain.Employees.Employee? employee = null;
        Booknova.Domain.Services.EmployeeServiceOffer? offer = null;
        Domain.Packages.ClientPackage? clientPackage = null;
        if (request.ClientPackageId.HasValue)
        {
            clientPackage = await clientPackageRepository.GetWithDetailsAsync(request.ClientPackageId.Value, ct);
            if (clientPackage is null) return Result.NotFound("Client package not found");
            if (clientPackage.ClientId != request.ClientId) return Result.Forbidden("Package does not belong to the selected client");
        }

        if (request.OfferId.HasValue)
        {
            offer = await offerRepository.GetByIdAsync(request.OfferId.Value, ct);
            if (offer is null) return Result.NotFound("Offer not found");
            employee = await employeeRepository.GetByIdAsync(offer.EmployeeId, ct);
            if (employee is null) return Result.NotFound("Employee not found for offer");
        }
        else
        {
            if (!request.EmployeeId.HasValue) return Result.Invalid(new ValidationError("Employee or OfferId required"));
            employee = await employeeRepository.GetByIdAsync(request.EmployeeId.Value, ct);
            if (employee is null) return Result.NotFound("Employee not found");
        }

        if (currentUser.Roles.Contains("Employee") && currentUser.UserId.HasValue)
        {
            var currentEmployee = await employeeRepository.GetByUserIdAsync(currentUser.UserId.Value, ct);
            if (currentEmployee is null)
                return Result.Forbidden("Employee profile not found for current user");

            if (employee.Id != currentEmployee.Id)
                return Result.Forbidden("Employees can only create bookings for their own schedule");

            var employeeClients = await clientRepository.GetByEmployeeBookingsAsync(currentEmployee.Id, ct);
            if (!employeeClients.Any(c => c.Id == request.ClientId) && clientPackage is null)
                return Result.Forbidden("Employees can only create bookings for their own clients");
        }

        var salon = await salonRepository.GetByIdAsync(request.SalonId, ct);
        if (salon is null) return Result.NotFound("Salon not found");

        var serviceIds = new List<Guid>();
        if (offer is not null)
        {
            serviceIds.Add(offer.ServiceId);
        }
        else
        {
            serviceIds = request.ServiceIds is { Count: > 0 }
                ? request.ServiceIds.Distinct().ToList()
                : request.ServiceId.HasValue ? new List<Guid> { request.ServiceId.Value } : new List<Guid>();
        }

        if (serviceIds.Count == 0) return Result.Invalid(new ValidationError("At least one service is required"));

        var activeOffersForSalon = await offerRepository.GetOffersForSalonAsync(request.SalonId, null, ct);
        var employeeServiceIds = activeOffersForSalon
            .Where(o => o.EmployeeId == employee.Id && o.Active)
            .Select(o => o.ServiceId)
            .ToHashSet();

        if (employeeServiceIds.Count == 0)
            return Result.Error("Selected employee does not have active service offers");

        var outOfScopeService = serviceIds.FirstOrDefault(id => !employeeServiceIds.Contains(id));
        if (outOfScopeService != Guid.Empty)
            return Result.Forbidden("Employees can only book services assigned to them");

        var serviceTasks = serviceIds.Select(id => serviceRepository.GetByIdAsync(id, ct)).ToList();
        var fetchedServices = await Task.WhenAll(serviceTasks);

        var services = new List<Domain.Services.Service>();
        for (var i = 0; i < serviceIds.Count; i++)
        {
            var service = fetchedServices[i];
            if (service is null) return Result.NotFound("Service not found");
            if (!service.IsActive) return Result.Error($"{service.Name} is not active");
            services.Add(service);
        }

        var totalDuration = services.Aggregate(TimeSpan.Zero, (duration, service) => duration + service.TotalDuration.ToTimeSpan());

        var maxMinutes = bookingSettings.Value.MaxBookingDurationMinutes;
        if (totalDuration.TotalMinutes > maxMinutes)
            return Result.Invalid(new ValidationError($"Total booking duration exceeds the maximum allowed ({maxMinutes} minutes)."));

        var servicePrices = new List<(Domain.Services.Service Service, Domain.Shared.ValueObjects.Money Price)>(services.Count);
        var bookingStartUtc = request.StartsAt.Kind == DateTimeKind.Utc
            ? request.StartsAt
            : DateTime.SpecifyKind(request.StartsAt, DateTimeKind.Utc);
        var promotions = await employeePromotionRepository.GetByEmployeeAsync(employee.Id, ct);

        foreach (var service in services)
        {
            Domain.Shared.ValueObjects.Money effectivePrice;
            if (offer is not null && offer.ServiceId == service.Id)
            {
                effectivePrice = new Domain.Shared.ValueObjects.Money(offer.EffectivePrice ?? offer.BasePrice, service.Price.Currency);
            }
            else
            {
                var bestDiscount = promotions
                    .Where(x => x.AppliesTo(employee.Id, service.Id, bookingStartUtc))
                    .OrderByDescending(x => x.DiscountPercent)
                    .Select(x => x.DiscountPercent)
                    .FirstOrDefault();

                if (bestDiscount > 0)
                {
                    var discounted = Math.Round(service.Price.Amount * (1m - (bestDiscount / 100m)), 2, MidpointRounding.AwayFromZero);
                    effectivePrice = new Domain.Shared.ValueObjects.Money(discounted, service.Price.Currency);
                }
                else
                {
                    effectivePrice = service.Price;
                }
            }

            servicePrices.Add((service, effectivePrice));
        }

        if (clientPackage is not null)
        {
            if (serviceIds.Count != 1)
                return Result.Invalid(new ValidationError("Package booking supports exactly one service."));
            if (clientPackage.ServiceId != serviceIds[0])
                return Result.Conflict("Package service does not match selected service.");
        }

        var totalPrice = servicePrices.Aggregate(
            new Domain.Shared.ValueObjects.Money(0, services[0].Price.Currency),
            (price, item) => price.Add(item.Price));

        var endsAt = request.StartsAt.Add(totalDuration);
        var timeSlot = new TimeSlot(request.StartsAt, endsAt);
        var advancePaymentAmount = ResolveAdvancePaymentAmount(salon, employee, totalPrice.Amount);

        var targetEmployeeId = employee.Id;
        var hasHold = await temporaryHoldRepository.HasOverlappingHoldAsync(targetEmployeeId, timeSlot, ct);
        if (hasHold) return Result.Conflict("The selected time slot is temporarily held by another user");

        var hasOverlap = await bookingRepository.HasOverlapAsync(targetEmployeeId, timeSlot, ct: ct);
        if (hasOverlap) return Result.Conflict("The selected time slot is no longer available");

        var bookingDate = DateOnly.FromDateTime(request.StartsAt);
        if (clientPackage is not null && !clientPackage.IsUsableOn(bookingDate))
            return Result.Conflict("Package is not usable on the selected date.");

        var booking = new Booking(
            tenantId, request.SalonId, request.LocationId,
            targetEmployeeId, request.ClientId,
            timeSlot, totalPrice, request.Notes,
            advancePaymentAmount > 0,
            advancePaymentAmount,
            clientPackage?.Id,
            ParseSource(request.Source));

        var slotStart = request.StartsAt;
        foreach (var servicePrice in servicePrices)
        {
            var slotEnd = slotStart.Add(servicePrice.Service.TotalDuration.ToTimeSpan());
            booking.AddSlot(servicePrice.Service.Id, targetEmployeeId, new TimeSlot(slotStart, slotEnd), servicePrice.Price);
            slotStart = slotEnd;
        }
        booking.Confirm();

        // create temporary hold (session key) to protect slot until payment/confirm
        var sessionKey = Guid.NewGuid().ToString();
        var hold = new Booknova.Domain.Bookings.TemporaryHold(tenantId, targetEmployeeId, serviceIds.First(), timeSlot, sessionKey, bookingSettings.Value.TemporaryHoldMinutes);
        await temporaryHoldRepository.AddAsync(hold, ct);

        await bookingRepository.AddAsync(booking, ct);
        if (clientPackage is not null)
        {
            clientPackage.ReserveSession(booking.Id, bookingDate);
            clientPackageRepository.Update(clientPackage);
        }

        var notification = new Notification(
            tenantId,
            request.ClientId,
            "booking",
            "Booking confirmed",
            $"Your appointment at {salon.Name} is confirmed for {request.StartsAt:ddd, d MMM yyyy HH:mm}.");
        await notificationRepository.AddAsync(notification, ct);

        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(booking.Id);
    }

    private static BookingSource ParseSource(string? source) =>
        Enum.TryParse<BookingSource>(source, ignoreCase: true, out var parsed)
            ? parsed
            : BookingSource.ClientPortal;

    private static decimal ResolveAdvancePaymentAmount(
        Domain.Salons.Salon salon,
        Domain.Employees.Employee employee,
        decimal totalAmount)
    {
        var employeeOverride = employee.RequiresAdvancePaymentOverride;
        var required = employeeOverride ?? salon.RequiresAdvancePayment;
        if (!required) return 0;

        var configuredAmount = employeeOverride.HasValue
            ? employee.AdvancePaymentAmount ?? 0
            : salon.AdvancePaymentAmount;

        return Math.Min(configuredAmount, totalAmount);
    }
}
