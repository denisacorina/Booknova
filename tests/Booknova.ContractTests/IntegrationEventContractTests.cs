using System.Text.Json;
using Booknova.SharedContracts.Bookings;
using Booknova.SharedContracts.Integration;

namespace Booknova.ContractTests;

public sealed class IntegrationEventContractTests
{
    [Fact]
    public void BookingCreatedV1_SerializesWithStableCamelCaseShape()
    {
        var bookingId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var tenantId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var salonId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        var locationId = Guid.Parse("44444444-4444-4444-4444-444444444444");
        var employeeId = Guid.Parse("55555555-5555-5555-5555-555555555555");
        var clientId = Guid.Parse("66666666-6666-6666-6666-666666666666");
        var occurredAt = DateTimeOffset.Parse("2026-08-08T10:00:00Z");
        var payload = new BookingCreatedV1(
            bookingId,
            tenantId,
            salonId,
            locationId,
            employeeId,
            clientId,
            DateTimeOffset.Parse("2026-08-09T09:00:00Z"),
            DateTimeOffset.Parse("2026-08-09T10:00:00Z"),
            150.00m,
            "RON");
        var envelope = new IntegrationEventEnvelope<BookingCreatedV1>(
            Guid.Parse("77777777-7777-7777-7777-777777777777"),
            occurredAt,
            "contract-test",
            "booking.created",
            1,
            payload);

        var json = JsonSerializer.Serialize(envelope, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        Assert.Equal("booking.created", root.GetProperty("eventType").GetString());
        Assert.Equal(1, root.GetProperty("schemaVersion").GetInt32());
        Assert.Equal("contract-test", root.GetProperty("correlationId").GetString());
        Assert.Equal(bookingId, root.GetProperty("data").GetProperty("bookingId").GetGuid());
        Assert.Equal("RON", root.GetProperty("data").GetProperty("currency").GetString());
        Assert.Equal(10, root.GetProperty("data").EnumerateObject().Count());
    }
}
