using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Bookings.Queries.GetBookings;

public sealed class GetBookingsQueryHandler(
    IBookingRepository bookingRepository,
    IClientRepository clientRepository,
    IEmployeeRepository employeeRepository,
    IServiceRepository serviceRepository,
    ICurrentUserService currentUser)
    : IRequestHandler<GetBookingsQuery, Result<PagedBookingsResult>>
{
    public async Task<Result<PagedBookingsResult>> Handle(GetBookingsQuery request, CancellationToken ct)
    {
        IList<Domain.Bookings.Booking> bookings;

        if (currentUser.Roles.Contains("Employee") && currentUser.UserId.HasValue)
        {
            var employee = await employeeRepository.GetByUserIdAsync(currentUser.UserId.Value, ct);
            bookings = employee is null
                ? []
                : await bookingRepository.GetByEmployeeAndDateAsync(employee.Id, request.Date, ct);
        }
        else
        {
            bookings = await bookingRepository.GetBySalonAndDateAsync(request.SalonId, request.Date, ct);
        }

        var totalCount = bookings.Count;
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);
        var paged = bookings
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        var items = new List<BookingDto>(paged.Count);

        foreach (var booking in paged)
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
                booking.AdvancePaymentAmount,
                booking.AdvancePaymentStatus.ToString()));
        }

        return Result.Success(new PagedBookingsResult(items, totalCount, page, pageSize));
    }
}
