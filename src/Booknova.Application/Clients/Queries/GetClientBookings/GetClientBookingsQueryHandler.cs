using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Clients.Queries.GetClientBookings;

public sealed class GetClientBookingsQueryHandler(
    IBookingRepository bookingRepository,
    IEmployeeRepository employeeRepository,
    IServiceRepository serviceRepository)
    : IRequestHandler<GetClientBookingsQuery, Result<IList<ClientBookingDto>>>
{
    public async Task<Result<IList<ClientBookingDto>>> Handle(GetClientBookingsQuery request, CancellationToken ct)
    {
        var bookings = await bookingRepository.GetByClientAsync(request.ClientId, ct);
        var items = new List<ClientBookingDto>(bookings.Count);

        foreach (var booking in bookings.OrderByDescending(b => b.TimeSlot.Start))
        {
            var employee  = await employeeRepository.GetByIdAsync(booking.EmployeeId, ct);
            var serviceNames = new List<string>();
            foreach (var slot in booking.Slots)
            {
                var service = await serviceRepository.GetByIdAsync(slot.ServiceId, ct);
                if (service is not null) serviceNames.Add(service.Name);
            }

            items.Add(new ClientBookingDto(
                booking.Id,
                serviceNames.Count == 0 ? "Service" : string.Join(" + ", serviceNames),
                employee?.FullName ?? "Team member",
                booking.TimeSlot.Start,
                booking.TimeSlot.End,
                booking.Status.ToString(),
                booking.TotalPrice.Amount,
                booking.AdvancePaymentRequired,
                booking.AdvancePaymentAmount));
        }

        return Result.Success<IList<ClientBookingDto>>(items);
    }
}
