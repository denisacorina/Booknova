using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Bookings;
using Booknova.Domain.Bookings.ValueObjects;
using MediatR;

namespace Booknova.Application.Bookings.Commands.CreateBooking;

public sealed class CreateBookingCommandHandler(
    IBookingRepository bookingRepository,
    IClientRepository clientRepository,
    IRepository<Domain.Services.Service> serviceRepository,
    ICurrentTenantService currentTenant,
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

        var serviceIds = request.ServiceIds is { Count: > 0 }
            ? request.ServiceIds.Distinct().ToList()
            : request.ServiceId.HasValue ? [request.ServiceId.Value] : [];

        if (serviceIds.Count == 0) return Result.Invalid(new ValidationError("At least one service is required"));

        var services = new List<Domain.Services.Service>();
        foreach (var serviceId in serviceIds)
        {
            var service = await serviceRepository.GetByIdAsync(serviceId, ct);
            if (service is null) return Result.NotFound("Service not found");
            if (!service.IsActive) return Result.Error($"{service.Name} is not active");
            services.Add(service);
        }

        var totalDuration = services.Aggregate(TimeSpan.Zero, (duration, service) => duration + service.TotalDuration.ToTimeSpan());
        var totalPrice = services.Aggregate(
            new Domain.Shared.ValueObjects.Money(0, services[0].Price.Currency),
            (price, service) => price.Add(service.Price));

        var endsAt = request.StartsAt.Add(totalDuration);
        var timeSlot = new TimeSlot(request.StartsAt, endsAt);

        var hasOverlap = await bookingRepository.HasOverlapAsync(request.EmployeeId, timeSlot, ct: ct);
        if (hasOverlap) return Result.Conflict("The selected time slot is no longer available");

        var booking = new Booking(
            tenantId, request.SalonId, request.LocationId,
            request.EmployeeId, request.ClientId,
            timeSlot, totalPrice, request.Notes);

        var slotStart = request.StartsAt;
        foreach (var service in services)
        {
            var slotEnd = slotStart.Add(service.TotalDuration.ToTimeSpan());
            booking.AddSlot(service.Id, request.EmployeeId, new TimeSlot(slotStart, slotEnd), service.Price);
            slotStart = slotEnd;
        }
        booking.Confirm();

        await bookingRepository.AddAsync(booking, ct);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(booking.Id);
    }
}
