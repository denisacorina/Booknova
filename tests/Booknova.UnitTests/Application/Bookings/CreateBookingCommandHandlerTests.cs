using Ardalis.Result;
using Booknova.Application.Bookings.Commands.CreateBooking;
using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Clients;
using Booknova.Domain.Shared.ValueObjects;
using NSubstitute;

namespace Booknova.UnitTests.Application.Bookings;

public class CreateBookingCommandHandlerTests
{
    [Fact]
    public async Task Handle_BlacklistedClient_ReturnsConflict()
    {
        var bookingRepository = Substitute.For<IBookingRepository>();
        var clientRepository = Substitute.For<IClientRepository>();
        var serviceRepository = Substitute.For<IRepository<Booknova.Domain.Services.Service>>();
        var currentTenant = Substitute.For<ICurrentTenantService>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var tenantId = Guid.NewGuid();
        currentTenant.GetTenantIdOrThrow().Returns(tenantId);

        var client = new Client(tenantId, "Ana", "Pop", new Email("ana@example.com"), null);
        client.Blacklist("Repeated no-shows");
        clientRepository.GetByIdAsync(client.Id, Arg.Any<CancellationToken>()).Returns(client);

        var handler = new CreateBookingCommandHandler(
            bookingRepository,
            clientRepository,
            serviceRepository,
            currentTenant,
            unitOfWork);

        var command = new CreateBookingCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            client.Id,
            Guid.NewGuid(),
            null,
            DateTime.UtcNow.AddHours(2),
            null);

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.Equal(ResultStatus.Conflict, result.Status);
        await bookingRepository.DidNotReceive().AddAsync(Arg.Any<Booknova.Domain.Bookings.Booking>(), Arg.Any<CancellationToken>());
        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
