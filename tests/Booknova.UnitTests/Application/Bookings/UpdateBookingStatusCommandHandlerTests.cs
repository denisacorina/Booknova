using Booknova.Application.Bookings.Commands.UpdateBookingStatus;
using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Bookings;
using Booknova.Domain.Bookings.ValueObjects;
using Booknova.Domain.Clients;
using Booknova.Domain.Shared.ValueObjects;
using Microsoft.Extensions.Logging;
using NSubstitute;

namespace Booknova.UnitTests.Application.Bookings;

public class UpdateBookingStatusCommandHandlerTests
{
    [Fact]
    public async Task Handle_NoShow_IncrementsClientNoShowCount()
    {
        var bookingRepository = Substitute.For<IBookingRepository>();
        var clientRepository = Substitute.For<IClientRepository>();
        var logger = Substitute.For<ILogger<UpdateBookingStatusCommandHandler>>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var tenantId = Guid.NewGuid();
        var client = new Client(tenantId, "Jane", "Doe", new Email("jane@example.com"), null);

        var start = DateTime.UtcNow.AddHours(1);
        var booking = new Booking(
            tenantId,
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            client.Id,
            new TimeSlot(start, start.AddMinutes(45)),
            new Money(55, "EUR"));
        booking.Confirm();

        bookingRepository.GetByIdAsync(booking.Id, Arg.Any<CancellationToken>()).Returns(booking);
        clientRepository.GetByIdAsync(client.Id, Arg.Any<CancellationToken>()).Returns(client);

        var clientPackageRepository = Substitute.For<IClientPackageRepository>();
        var handler = new UpdateBookingStatusCommandHandler(bookingRepository, clientRepository, clientPackageRepository, logger, unitOfWork);

        var result = await handler.Handle(new UpdateBookingStatusCommand(booking.Id, "NoShow"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, client.NoShowCount);
        Assert.Equal(Booknova.Domain.Bookings.Enums.BookingStatus.NoShow, booking.Status);
        await unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
