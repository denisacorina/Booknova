using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Bookings.Queries.GetBookings;

public sealed class GetBookingsQueryHandler(
    IBookingRepository bookingRepository,
    IClientRepository clientRepository,
    IEmployeeRepository employeeRepository,
    IServiceRepository serviceRepository)
    : IRequestHandler<GetBookingsQuery, Result<IList<BookingDto>>>
{
    public async Task<Result<IList<BookingDto>>> Handle(GetBookingsQuery request, CancellationToken ct)
    {
        var bookings = await bookingRepository.GetBySalonAndDateAsync(request.SalonId, request.Date, ct);
        var items = new List<BookingDto>(bookings.Count);

        foreach (var booking in bookings)
        {
            var client = await clientRepository.GetByIdAsync(booking.ClientId, ct);
            var employee = await employeeRepository.GetByIdAsync(booking.EmployeeId, ct);
            var serviceNames = new List<string>();
            foreach (var slot in booking.Slots)
            {
                var service = await serviceRepository.GetByIdAsync(slot.ServiceId, ct);
                if (service is not null) serviceNames.Add(service.Name);
            }

            items.Add(new BookingDto(
                booking.Id,
                booking.SalonId,
                booking.EmployeeId,
                booking.Slots.Select(slot => slot.ServiceId).ToList(),
                client?.FullName ?? "Client",
                serviceNames.Count == 0 ? "Service" : string.Join(" + ", serviceNames),
                employee?.FullName ?? "Team member",
                booking.TimeSlot.Start,
                booking.TimeSlot.End,
                booking.Status.ToString(),
                booking.TotalPrice.Amount,
                booking.AdvancePaymentRequired,
                booking.AdvancePaymentAmount));
        }

        return Result.Success<IList<BookingDto>>(items);
    }
}
