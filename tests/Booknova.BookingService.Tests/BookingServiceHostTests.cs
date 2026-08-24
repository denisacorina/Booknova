using System.Net;
using System.Text.Json;
using Booknova.BookingService.Middleware;

namespace Booknova.BookingService.Tests;

public sealed class BookingServiceHostTests(BookingServiceFactory factory)
    : IClassFixture<BookingServiceFactory>
{
    [Fact]
    public async Task Liveness_DoesNotDependOnTheDatabase()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("booking", body.RootElement.GetProperty("service").GetString());
        Assert.Equal("Healthy", body.RootElement.GetProperty("status").GetString());
    }

    [Fact]
    public async Task OpenApiDocument_IsPublishedAtTheServiceConventionPath()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/openapi/v1/swagger.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Booknova Booking API", body.RootElement.GetProperty("info").GetProperty("title").GetString());
        Assert.True(body.RootElement.GetProperty("paths").TryGetProperty("/api/bookings", out _));
    }

    [Fact]
    public async Task CorrelationId_IsEchoedToTheCaller()
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "learning-request-123");

        var response = await client.SendAsync(request);

        Assert.Equal(
            "learning-request-123",
            response.Headers.GetValues(CorrelationIdMiddleware.HeaderName).Single());
    }

    [Fact]
    public async Task InvalidCorrelationId_IsReplaced()
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, new string('a', 129));

        var response = await client.SendAsync(request);
        var correlationId = response.Headers.GetValues(CorrelationIdMiddleware.HeaderName).Single();

        Assert.Equal(32, correlationId.Length);
        Assert.True(Guid.TryParseExact(correlationId, "N", out _));
    }
}
