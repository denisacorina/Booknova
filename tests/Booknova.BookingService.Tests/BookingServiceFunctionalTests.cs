using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Booknova.BookingService.Application;
using Booknova.BookingService.Domain;
using Booknova.BookingService.Persistence;
using Booknova.BookingService.Integration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.IdentityModel.Tokens;

namespace Booknova.BookingService.Tests;

public sealed class BookingServiceFunctionalTests(BookingServiceFactory factory)
    : IClassFixture<BookingServiceFactory>
{
    private static readonly Guid TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid SalonId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid LocationId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private static readonly Guid EmployeeId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    private static readonly Guid ClientId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");
    private static readonly Guid ServiceId = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff");

    [Fact]
    public async Task CompleteLifecycle_PreservesBookingBehaviorAndWritesOutbox()
    {
        var start = await SeedAsync(advancePayment: true);
        using var client = CreateAuthenticatedClient();

        var availableBefore = await client.GetFromJsonAsync<List<AvailableSlotResponse>>(
            $"/api/bookings/available-slots?employeeId={EmployeeId}&serviceId={ServiceId}&locationId={LocationId}&date={DateOnly.FromDateTime(start):yyyy-MM-dd}");
        Assert.Contains(availableBefore!, slot => slot.Start == start);

        var bookingId = await CreateBookingAsync(client, start);

        var availableAfter = await client.GetFromJsonAsync<List<AvailableSlotResponse>>(
            $"/api/bookings/available-slots?employeeId={EmployeeId}&serviceId={ServiceId}&locationId={LocationId}&date={DateOnly.FromDateTime(start):yyyy-MM-dd}");
        Assert.DoesNotContain(availableAfter!, slot => slot.Start == start);

        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync($"/api/bookings/{bookingId}/mark-paid", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync($"/api/bookings/{bookingId}/start", null)).StatusCode);
        var complete = await client.PostAsJsonAsync($"/api/bookings/{bookingId}/complete-with-note", new CompleteBookingWithNoteRequest("Excellent consultation"));
        Assert.Equal(HttpStatusCode.NoContent, complete.StatusCode);

        var page = await client.GetFromJsonAsync<BookingPageResponse>(
            $"/api/bookings?salonId={SalonId}&date={DateOnly.FromDateTime(start):yyyy-MM-dd}");
        var booking = Assert.Single(page!.Items);
        Assert.Equal("Completed", booking.Status);
        Assert.Equal("Received", booking.AdvancePaymentStatus);
        Assert.Equal(100m, booking.TotalAmount);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
        var eventTypes = db.OutboxMessages.Select(message => message.EventType).ToArray();
        Assert.Contains("booking.created", eventTypes);
        Assert.Contains("booking.notification-requested", eventTypes);
        Assert.Contains("booking.advance-payment-received", eventTypes);
        Assert.Contains("booking.status-changed", eventTypes);
        Assert.Contains("client.booking-note-requested", eventTypes);
    }

    [Fact]
    public async Task Reschedule_RechecksScheduleOverlapAndPromotionalPrice()
    {
        var start = await SeedAsync(advancePayment: false, promotionDiscount: 20);
        using var client = CreateAuthenticatedClient();
        var bookingId = await CreateBookingAsync(client, start);
        var newStart = start.AddDays(1).AddHours(1);

        var response = await client.PatchAsJsonAsync($"/api/bookings/{bookingId}/reschedule",
            new RescheduleBookingRequest(EmployeeId, newStart, newStart.AddMinutes(60)));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var page = await client.GetFromJsonAsync<BookingPageResponse>(
            $"/api/bookings?salonId={SalonId}&date={DateOnly.FromDateTime(newStart):yyyy-MM-dd}");
        var booking = Assert.Single(page!.Items);
        Assert.Equal(newStart, booking.StartsAt);
        Assert.Equal(80m, booking.TotalAmount);
    }

    [Fact]
    public async Task Cancel_ReleasesBookingAndAllowsTheSlotAgain()
    {
        var start = await SeedAsync();
        using var client = CreateAuthenticatedClient();
        var bookingId = await CreateBookingAsync(client, start);

        var response = await client.DeleteAsync($"/api/bookings/{bookingId}?reason=Client%20request");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var page = await client.GetFromJsonAsync<BookingPageResponse>(
            $"/api/bookings?salonId={SalonId}&date={DateOnly.FromDateTime(start):yyyy-MM-dd}");
        Assert.Equal("Cancelled", Assert.Single(page!.Items).Status);
    }

    [Fact]
    public async Task NoShow_EmitsClientUpdateRequestWithoutWritingClientOwnershipData()
    {
        var start = await SeedAsync();
        using var client = CreateAuthenticatedClient();
        var bookingId = await CreateBookingAsync(client, start);

        var response = await client.PostAsJsonAsync($"/api/bookings/{bookingId}/status", new UpdateBookingStatusRequest("NoShow"));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
        Assert.Equal(0, db.Clients.Single().NoShowCount);
        Assert.Contains(db.OutboxMessages, message => message.EventType == "client.no-show-recording-requested");
    }

    [Fact]
    public async Task DifferentTenant_CannotReadOrMutateBooking()
    {
        var start = await SeedAsync();
        using var ownerClient = CreateAuthenticatedClient();
        var bookingId = await CreateBookingAsync(ownerClient, start);
        using var otherTenantClient = CreateAuthenticatedClient(Guid.Parse("99999999-9999-9999-9999-999999999999"));

        var cancel = await otherTenantClient.DeleteAsync($"/api/bookings/{bookingId}");

        Assert.Equal(HttpStatusCode.NotFound, cancel.StatusCode);
    }

    [Fact]
    public async Task Automation_SendsEachReminderOnceAndMarksExpiredBookingNoShow()
    {
        await factory.ResetDatabaseAsync();
        var reminderStart = DateTime.UtcNow.AddHours(1);
        var expiredStart = DateTime.UtcNow.AddHours(-2);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
            db.Clients.Add(new ClientProjection { Id = ClientId, TenantId = TenantId, FullName = "Test Client", Email = "client@example.com" });
            db.Salons.Add(new SalonProjection { Id = SalonId, TenantId = TenantId, Name = "Test Salon" });
            db.Employees.Add(new EmployeeProjection { Id = EmployeeId, TenantId = TenantId, SalonId = SalonId, FullName = "Test Employee" });
            db.Services.Add(new ServiceProjection { Id = ServiceId, TenantId = TenantId, SalonId = SalonId, Name = "Test Service", DurationMinutes = 60 });

            var reminder = CreateDomainBooking(reminderStart);
            var expired = CreateDomainBooking(expiredStart);
            db.Bookings.AddRange(reminder, expired);
            await db.SaveChangesAsync();
        }

        var automation = new BookingAutomationWorker(
            factory.Services.GetRequiredService<IServiceScopeFactory>(),
            new ConfigurationBuilder().Build(),
            NullLogger<BookingAutomationWorker>.Instance);
        await automation.RunOnceAsync(CancellationToken.None);
        await automation.RunOnceAsync(CancellationToken.None);

        using var verificationScope = factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<BookingDbContext>();
        Assert.Equal(BookingStatus.NoShow, verificationDb.Bookings.Single(item => item.StartsAtUtc == expiredStart).Status);
        Assert.Single(verificationDb.BookingAutomationMarkers.Where(item => item.Kind == "reminder-1h"));
        Assert.Single(verificationDb.OutboxMessages.Where(item =>
            item.EventType == "booking.notification-requested" && item.Payload.Contains("booking-reminder")));
        Assert.Contains(verificationDb.OutboxMessages, item => item.EventType == "client.no-show-recording-requested");
    }

    private static Booking CreateDomainBooking(DateTime start)
    {
        var booking = new Booking(TenantId, SalonId, LocationId, EmployeeId, ClientId, start, start.AddHours(1),
            100, "RON", null, 0, null, BookingSource.ManagerDirect);
        booking.AddSlot(ServiceId, EmployeeId, start, start.AddHours(1), 100, "RON");
        booking.Confirm();
        return booking;
    }

    private async Task<DateTime> SeedAsync(bool advancePayment = false, decimal promotionDiscount = 0)
    {
        await factory.ResetDatabaseAsync();
        var date = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(7));
        var start = date.ToDateTime(new TimeOnly(10, 0), DateTimeKind.Utc);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
        db.Clients.Add(new ClientProjection { Id = ClientId, TenantId = TenantId, FullName = "Test Client" });
        db.Salons.Add(new SalonProjection
        {
            Id = SalonId,
            TenantId = TenantId,
            Name = "Test Salon",
            RequiresAdvancePayment = advancePayment,
            AdvancePaymentAmount = advancePayment ? 25 : 0
        });
        db.Employees.Add(new EmployeeProjection
        {
            Id = EmployeeId,
            TenantId = TenantId,
            SalonId = SalonId,
            FullName = "Test Employee",
            IsActive = true
        });
        db.Services.Add(new ServiceProjection
        {
            Id = ServiceId,
            TenantId = TenantId,
            SalonId = SalonId,
            Name = "Test Service",
            PriceAmount = 100,
            Currency = "RON",
            DurationMinutes = 60,
            IsActive = true
        });
        db.EmployeeServiceOffers.Add(new EmployeeServiceOfferProjection
        {
            Id = Guid.NewGuid(),
            TenantId = TenantId,
            SalonId = SalonId,
            EmployeeId = EmployeeId,
            ServiceId = ServiceId,
            BasePrice = 100,
            EffectivePrice = 100,
            DurationMinutes = 60,
            Active = true
        });
        foreach (var workingDate in new[] { date, date.AddDays(1) })
        {
            db.EmployeeSchedules.Add(new EmployeeScheduleProjection
            {
                Id = Guid.NewGuid(),
                TenantId = TenantId,
                EmployeeId = EmployeeId,
                LocationId = LocationId,
                Day = workingDate.DayOfWeek,
                StartsAt = new TimeOnly(8, 0),
                EndsAt = new TimeOnly(18, 0)
            });
        }
        if (promotionDiscount > 0)
        {
            db.Promotions.Add(new PromotionProjection
            {
                Id = Guid.NewGuid(),
                TenantId = TenantId,
                EmployeeId = EmployeeId,
                ServiceId = ServiceId,
                DiscountPercent = promotionDiscount,
                StartsAtUtc = start.AddDays(-1),
                EndsAtUtc = start.AddDays(3),
                IsActive = true
            });
        }
        await db.SaveChangesAsync();
        return start;
    }

    private HttpClient CreateAuthenticatedClient(Guid? tenantId = null)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(tenantId ?? TenantId));
        return client;
    }

    private static string CreateToken(Guid tenantId)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("booknova-contract-test-key-at-least-32-characters"));
        var token = new JwtSecurityToken(
            issuer: "booknova-api",
            audience: "booknova-clients",
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, Guid.NewGuid().ToString()),
                new Claim("tenant_id", tenantId.ToString()),
                new Claim(ClaimTypes.Role, "SalonManager")
            ],
            expires: DateTime.UtcNow.AddMinutes(10),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static async Task<Guid> CreateBookingAsync(HttpClient client, DateTime startsAt)
    {
        var response = await client.PostAsJsonAsync("/api/bookings", new CreateBookingRequest(
            SalonId,
            LocationId,
            EmployeeId,
            ClientId,
            ServiceId,
            null,
            startsAt,
            "Functional test"));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return body.RootElement.GetProperty("id").GetGuid();
    }
}
