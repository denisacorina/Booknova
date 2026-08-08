using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Clients.Queries.GetMyBookings;

public sealed class GetMyBookingsQueryHandler(
    IClientRepository clients,
    IBookingRepository bookings,
    IServiceRepository services,
    IEmployeeRepository employees,
    ISalonRepository salons,
    ICurrentUserService currentUser)
    : IRequestHandler<GetMyBookingsQuery, Result<IList<MyBookingDto>>>
{
    public async Task<Result<IList<MyBookingDto>>> Handle(GetMyBookingsQuery request, CancellationToken ct)
    {
        var email = currentUser.Email;
        if (string.IsNullOrWhiteSpace(email))
            return Result.Unauthorized();

        var client = await clients.GetByEmailAsync(email, ct);
        if (client is null)
            return Result.Success<IList<MyBookingDto>>([]);

        var clientBookings = await bookings.GetByClientAsync(client.Id, ct);
        var result = new List<MyBookingDto>();

        foreach (var booking in clientBookings.OrderByDescending(b => b.TimeSlot.Start))
        {
            var firstSlot = booking.Slots.FirstOrDefault();
            var service = firstSlot is not null ? await services.GetByIdAsync(firstSlot.ServiceId, ct) : null;
            var employee = await employees.GetByIdAsync(booking.EmployeeId, ct);
            var salon = await salons.GetWithLocationsAsync(booking.SalonId, ct);

            var serviceIds = booking.Slots.Select(s => s.ServiceId).Distinct().ToList<Guid>();
            var location = salon?.Locations.FirstOrDefault(l => l.Id == booking.LocationId)
                        ?? salon?.Locations.FirstOrDefault();
            var locationCity = location?.Address.City;

            result.Add(new MyBookingDto(
                booking.Id,
                service?.Name ?? "Appointment",
                employee?.FullName ?? "Staff",
                salon?.Name ?? "Salon",
                booking.TimeSlot.Start,
                booking.TimeSlot.End,
                booking.Status.ToString(),
                booking.TotalPrice.Amount,
                booking.AdvancePaymentRequired,
                booking.AdvancePaymentAmount,
                booking.EmployeeId,
                booking.LocationId,
                serviceIds,
                locationCity));
        }

        return Result.Success<IList<MyBookingDto>>(result);
    }
}
