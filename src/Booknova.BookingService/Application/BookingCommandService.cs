using System.Data;
using Booknova.BookingService.Domain;
using Booknova.BookingService.Persistence;
using Booknova.SharedContracts.Bookings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Booknova.BookingService.Application;

public sealed class BookingOptions
{
    public const string SectionName = "Booking";
    public int MaxBookingDurationMinutes { get; set; } = 480;
    public int TemporaryHoldMinutes { get; set; } = 10;
}

public sealed class BookingCommandService(
    BookingDbContext db,
    CurrentRequestContext requestContext,
    OutboxWriter outbox,
    IOptions<BookingOptions> options)
{
    public async Task<OperationResult<Guid>> CreateAsync(CreateBookingRequest request, CancellationToken cancellationToken)
    {
        if (request.SalonId == Guid.Empty || request.LocationId == Guid.Empty || request.ClientId == Guid.Empty)
            return OperationResult<Guid>.Fail(OperationError.Validation, "Salon, location, and client are required.");
        if (request.StartsAt.ToUniversalTime() <= DateTime.UtcNow)
            return OperationResult<Guid>.Fail(OperationError.Validation, "Booking must be in the future.");
        if (request.Notes?.Length > 1000)
            return OperationResult<Guid>.Fail(OperationError.Validation, "Notes cannot exceed 1000 characters.");

        var tenantId = requestContext.TenantId;
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var client = await db.Clients.SingleOrDefaultAsync(item => item.TenantId == tenantId && item.Id == request.ClientId, cancellationToken);
        if (client is null) return OperationResult<Guid>.Fail(OperationError.NotFound, "Client not found.");
        if (client.IsBlacklisted)
            return OperationResult<Guid>.Fail(OperationError.Conflict,
                string.IsNullOrWhiteSpace(client.BlacklistReason) ? "This client is blacklisted." : $"This client is blacklisted: {client.BlacklistReason}");

        var salon = await db.Salons.SingleOrDefaultAsync(item => item.TenantId == tenantId && item.Id == request.SalonId, cancellationToken);
        if (salon is null) return OperationResult<Guid>.Fail(OperationError.NotFound, "Salon not found.");

        EmployeeServiceOfferProjection? selectedOffer = null;
        EmployeeProjection? employee;
        if (request.OfferId.HasValue)
        {
            selectedOffer = await db.EmployeeServiceOffers.SingleOrDefaultAsync(item =>
                item.TenantId == tenantId && item.Id == request.OfferId && item.Active, cancellationToken);
            if (selectedOffer is null) return OperationResult<Guid>.Fail(OperationError.NotFound, "Offer not found.");
            employee = await db.Employees.SingleOrDefaultAsync(item => item.TenantId == tenantId && item.Id == selectedOffer.EmployeeId, cancellationToken);
        }
        else
        {
            if (!request.EmployeeId.HasValue)
                return OperationResult<Guid>.Fail(OperationError.Validation, "Employee or OfferId required.");
            employee = await db.Employees.SingleOrDefaultAsync(item => item.TenantId == tenantId && item.Id == request.EmployeeId, cancellationToken);
        }
        if (employee is null) return OperationResult<Guid>.Fail(OperationError.NotFound, "Employee not found.");
        if (!employee.IsActive) return OperationResult<Guid>.Fail(OperationError.Conflict, "Employee is not active.");
        if (employee.SalonId != request.SalonId) return OperationResult<Guid>.Fail(OperationError.Validation, "Employee must belong to the booking salon.");

        if (requestContext.Roles.Contains("Employee") && requestContext.UserId.HasValue)
        {
            var currentEmployee = await db.Employees.SingleOrDefaultAsync(item =>
                item.TenantId == tenantId && item.UserId == requestContext.UserId, cancellationToken);
            if (currentEmployee is null || currentEmployee.Id != employee.Id)
                return OperationResult<Guid>.Fail(OperationError.Forbidden, "Employees can only create bookings for their own schedule.");
            var isOwnClient = await db.Bookings.AnyAsync(item => item.TenantId == tenantId && item.EmployeeId == employee.Id && item.ClientId == client.Id, cancellationToken);
            if (!isOwnClient && !request.ClientPackageId.HasValue)
                return OperationResult<Guid>.Fail(OperationError.Forbidden, "Employees can only create bookings for their own clients.");
        }

        var serviceIds = selectedOffer is not null
            ? new List<Guid> { selectedOffer.ServiceId }
            : request.ServiceIds is { Count: > 0 }
                ? request.ServiceIds.Distinct().ToList()
                : request.ServiceId.HasValue ? [request.ServiceId.Value] : [];
        if (serviceIds.Count == 0)
            return OperationResult<Guid>.Fail(OperationError.Validation, "At least one service is required.");

        var activeEmployeeServices = await db.EmployeeServiceOffers.AsNoTracking()
            .Where(item => item.TenantId == tenantId && item.SalonId == request.SalonId && item.EmployeeId == employee.Id && item.Active)
            .Select(item => item.ServiceId)
            .ToListAsync(cancellationToken);
        if (activeEmployeeServices.Count == 0)
            return OperationResult<Guid>.Fail(OperationError.Failure, "Selected employee does not have active service offers.");
        if (serviceIds.Any(serviceId => !activeEmployeeServices.Contains(serviceId)))
            return OperationResult<Guid>.Fail(OperationError.Forbidden, "Employees can only book services assigned to them.");

        var services = await db.Services.Where(item => item.TenantId == tenantId && serviceIds.Contains(item.Id)).ToListAsync(cancellationToken);
        if (services.Count != serviceIds.Count) return OperationResult<Guid>.Fail(OperationError.NotFound, "Service not found.");
        if (services.Any(item => !item.IsActive)) return OperationResult<Guid>.Fail(OperationError.Conflict, "Selected service is not active.");
        var totalDuration = services.Sum(item => item.TotalDurationMinutes);
        if (totalDuration > options.Value.MaxBookingDurationMinutes)
            return OperationResult<Guid>.Fail(OperationError.Validation, $"Total booking duration exceeds the maximum allowed ({options.Value.MaxBookingDurationMinutes} minutes).");

        ClientPackageProjection? package = null;
        if (request.ClientPackageId.HasValue)
        {
            package = await db.ClientPackages.SingleOrDefaultAsync(item => item.TenantId == tenantId && item.Id == request.ClientPackageId, cancellationToken);
            if (package is null) return OperationResult<Guid>.Fail(OperationError.NotFound, "Client package not found.");
            if (package.ClientId != request.ClientId) return OperationResult<Guid>.Fail(OperationError.Forbidden, "Package does not belong to the selected client.");
            if (serviceIds.Count != 1 || package.ServiceId != serviceIds[0])
                return OperationResult<Guid>.Fail(OperationError.Conflict, "Package service does not match selected service.");
            if (!await IsPackageUsableAsync(package, DateOnly.FromDateTime(request.StartsAt), cancellationToken))
                return OperationResult<Guid>.Fail(OperationError.Conflict, "Package is not usable on the selected date.");
        }

        var startsAtUtc = NormalizeUtc(request.StartsAt);
        var endsAtUtc = startsAtUtc.AddMinutes(totalDuration);
        var now = DateTime.UtcNow;
        var hasHold = await db.TemporaryHolds.AnyAsync(item => item.TenantId == tenantId && item.EmployeeId == employee.Id &&
            item.ExpiresAtUtc > now && startsAtUtc < item.EndsAtUtc && endsAtUtc > item.StartsAtUtc, cancellationToken);
        if (hasHold) return OperationResult<Guid>.Fail(OperationError.Conflict, "The selected time slot is temporarily held by another user.");
        if (await HasOverlapAsync(tenantId, employee.Id, startsAtUtc, endsAtUtc, null, cancellationToken))
            return OperationResult<Guid>.Fail(OperationError.Conflict, "The selected time slot is no longer available.");

        var promotions = await db.Promotions.AsNoTracking().Where(item =>
            item.TenantId == tenantId && item.EmployeeId == employee.Id && serviceIds.Contains(item.ServiceId)).ToListAsync(cancellationToken);
        var pricedServices = services.Select(service =>
        {
            var offerPrice = selectedOffer?.ServiceId == service.Id ? selectedOffer.EffectivePrice ?? selectedOffer.BasePrice : (decimal?)null;
            var discount = promotions.Where(item => item.ServiceId == service.Id && item.AppliesAt(startsAtUtc))
                .Select(item => item.DiscountPercent).DefaultIfEmpty(0).Max();
            var amount = offerPrice ?? (discount > 0
                ? Math.Round(service.PriceAmount * (1m - discount / 100m), 2, MidpointRounding.AwayFromZero)
                : service.PriceAmount);
            return (Service: service, Amount: amount);
        }).ToList();
        var currency = pricedServices[0].Service.Currency;
        if (pricedServices.Any(item => item.Service.Currency != currency))
            return OperationResult<Guid>.Fail(OperationError.Validation, "All services in one booking must use the same currency.");
        var totalAmount = pricedServices.Sum(item => item.Amount);
        var advanceRequired = employee.RequiresAdvancePaymentOverride ?? salon.RequiresAdvancePayment;
        var configuredAdvance = employee.RequiresAdvancePaymentOverride.HasValue
            ? employee.AdvancePaymentAmount ?? 0
            : salon.AdvancePaymentAmount;
        var advanceAmount = advanceRequired ? Math.Min(configuredAdvance, totalAmount) : 0;

        var booking = new Booking(tenantId, request.SalonId, request.LocationId, employee.Id, request.ClientId,
            startsAtUtc, endsAtUtc, totalAmount, currency, request.Notes, advanceAmount, package?.Id, ParseSource(request.Source));
        var slotStart = startsAtUtc;
        foreach (var item in pricedServices)
        {
            var slotEnd = slotStart.AddMinutes(item.Service.TotalDurationMinutes);
            booking.AddSlot(item.Service.Id, employee.Id, slotStart, slotEnd, item.Amount, item.Service.Currency);
            slotStart = slotEnd;
        }
        booking.Confirm();
        db.Bookings.Add(booking);
        db.TemporaryHolds.Add(new TemporaryHold(tenantId, employee.Id, serviceIds[0], startsAtUtc, endsAtUtc, Guid.NewGuid().ToString("N"), options.Value.TemporaryHoldMinutes));
        if (package is not null)
        {
            package.ReservedSessions++;
            db.PackageReservations.Add(new PackageReservation(tenantId, package.Id, booking.Id, DateOnly.FromDateTime(startsAtUtc)));
            outbox.Add(tenantId, "client-package.booking-action", 1,
                new ClientPackageBookingActionV1(booking.Id, tenantId, package.Id, DateOnly.FromDateTime(startsAtUtc), "Reserve"));
        }

        outbox.Add(tenantId, "booking.created", 1, new BookingCreatedV1(booking.Id, tenantId, booking.SalonId, booking.LocationId,
            booking.EmployeeId, booking.ClientId, booking.StartsAtUtc, booking.EndsAtUtc, booking.TotalAmount, booking.Currency));
        outbox.Add(tenantId, "booking.notification-requested", 1, new BookingNotificationRequestedV1(booking.Id, tenantId,
            booking.ClientId, "booking-confirmed", "Booking confirmed", $"Your appointment at {salon.Name} is confirmed for {booking.StartsAtUtc:ddd, d MMM yyyy HH:mm}.",
            client.Email, client.FullName, services[0].Name, employee.FullName, salon.Name, booking.StartsAtUtc));

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return OperationResult<Guid>.Success(booking.Id);
    }

    public async Task<OperationResult> CancelAsync(Guid bookingId, string reason, CancellationToken cancellationToken)
    {
        var tenantId = requestContext.TenantId;
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var booking = await FindBookingAsync(tenantId, bookingId, cancellationToken);
        if (booking is null) return OperationResult.Fail(OperationError.NotFound, "Booking not found.");
        try { booking.Cancel(string.IsNullOrWhiteSpace(reason) ? "Cancelled by user" : reason); }
        catch (InvalidOperationException exception) { return OperationResult.Fail(OperationError.Conflict, exception.Message); }
        await ReleasePackageAsync(booking, cancellationToken);
        outbox.Add(tenantId, "booking.cancelled", 1, new BookingCancelledV1(
            booking.Id, tenantId, booking.SalonId, booking.ClientId, booking.StartsAtUtc, booking.EndsAtUtc, booking.CancellationReason!));
        var client = await db.Clients.AsNoTracking().SingleAsync(item => item.TenantId == tenantId && item.Id == booking.ClientId, cancellationToken);
        var service = await db.Services.AsNoTracking().SingleOrDefaultAsync(item => item.TenantId == tenantId && item.Id == booking.Slots.First().ServiceId, cancellationToken);
        outbox.Add(tenantId, "booking.notification-requested", 1, new BookingNotificationRequestedV1(
            booking.Id, tenantId, booking.ClientId, "booking-cancelled", "Booking cancelled",
            $"Your appointment for {service?.Name ?? "Appointment"} on {booking.StartsAtUtc:ddd, d MMM yyyy HH:mm} was cancelled.",
            client.Email, client.FullName, service?.Name ?? "Appointment", string.Empty, string.Empty, booking.StartsAtUtc,
            Reason: booking.CancellationReason));
        await SaveCommitAsync(transaction, cancellationToken);
        return OperationResult.Success();
    }

    public async Task<OperationResult> RescheduleAsync(Guid bookingId, RescheduleBookingRequest request, CancellationToken cancellationToken)
    {
        if (request.StartsAt.ToUniversalTime() <= DateTime.UtcNow || request.EndsAt <= request.StartsAt)
            return OperationResult.Fail(OperationError.Validation, "Booking must be rescheduled to a valid future time.");
        var tenantId = requestContext.TenantId;
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var booking = await FindBookingAsync(tenantId, bookingId, cancellationToken);
        if (booking is null) return OperationResult.Fail(OperationError.NotFound, "Booking not found.");
        var employee = await db.Employees.SingleOrDefaultAsync(item => item.TenantId == tenantId && item.Id == request.EmployeeId, cancellationToken);
        if (employee is null) return OperationResult.Fail(OperationError.NotFound, "Employee not found.");
        if (employee.SalonId != booking.SalonId) return OperationResult.Fail(OperationError.Validation, "Employee must belong to the booking salon.");
        var startsAtUtc = NormalizeUtc(request.StartsAt);
        var endsAtUtc = NormalizeUtc(request.EndsAt);
        var date = DateOnly.FromDateTime(startsAtUtc);
        if (booking.ClientPackageId.HasValue)
        {
            var package = await db.ClientPackages.SingleOrDefaultAsync(item => item.TenantId == tenantId && item.Id == booking.ClientPackageId, cancellationToken);
            if (package is null) return OperationResult.Fail(OperationError.NotFound, "Package linked to booking was not found.");
            if (!await IsPackageUsableAsync(package, date, cancellationToken)) return OperationResult.Fail(OperationError.Conflict, "Package is not usable on the selected reschedule date.");
        }
        var schedule = await db.EmployeeSchedules.SingleOrDefaultAsync(item => item.TenantId == tenantId && item.EmployeeId == employee.Id && item.Day == date.DayOfWeek, cancellationToken);
        if (schedule is null) return OperationResult.Fail(OperationError.Conflict, "Employee does not work on the selected date.");
        var startTime = TimeOnly.FromDateTime(startsAtUtc);
        var endTime = TimeOnly.FromDateTime(endsAtUtc);
        if (startTime < schedule.StartsAt || endTime > schedule.EndsAt) return OperationResult.Fail(OperationError.Conflict, "Selected time is outside employee working hours.");
        var overlapsBreak = await db.EmployeeBreaks.AnyAsync(item => item.TenantId == tenantId && item.ScheduleId == schedule.Id && startTime < item.EndsAt && endTime > item.StartsAt, cancellationToken);
        if (overlapsBreak) return OperationResult.Fail(OperationError.Conflict, "Selected time overlaps an employee break.");
        if (await HasOverlapAsync(tenantId, employee.Id, startsAtUtc, endsAtUtc, booking.Id, cancellationToken)) return OperationResult.Fail(OperationError.Conflict, "The selected time slot is no longer available.");

        var previousStart = booking.StartsAtUtc;
        var previousEnd = booking.EndsAtUtc;
        try { booking.Reschedule(employee.Id, startsAtUtc, endsAtUtc); }
        catch (InvalidOperationException exception) { return OperationResult.Fail(OperationError.Conflict, exception.Message); }
        var serviceIds = booking.Slots.Select(item => item.ServiceId).ToArray();
        var services = await db.Services.Where(item => item.TenantId == tenantId && serviceIds.Contains(item.Id)).ToListAsync(cancellationToken);
        var promotions = await db.Promotions.Where(item => item.TenantId == tenantId && item.EmployeeId == employee.Id && serviceIds.Contains(item.ServiceId)).ToListAsync(cancellationToken);
        booking.Reprice(services.ToDictionary(service => service.Id, service =>
        {
            var discount = promotions.Where(item => item.ServiceId == service.Id && item.AppliesAt(startsAtUtc)).Select(item => item.DiscountPercent).DefaultIfEmpty(0).Max();
            var amount = discount > 0 ? Math.Round(service.PriceAmount * (1m - discount / 100m), 2, MidpointRounding.AwayFromZero) : service.PriceAmount;
            return (amount, service.Currency);
        }));
        outbox.Add(tenantId, "booking.rescheduled", 1, new BookingRescheduledV1(
            booking.Id, tenantId, booking.SalonId, booking.ClientId, employee.Id, previousStart, previousEnd, startsAtUtc, endsAtUtc));
        var client = await db.Clients.AsNoTracking().SingleAsync(item => item.TenantId == tenantId && item.Id == booking.ClientId, cancellationToken);
        var salon = await db.Salons.AsNoTracking().SingleAsync(item => item.TenantId == tenantId && item.Id == booking.SalonId, cancellationToken);
        outbox.Add(tenantId, "booking.notification-requested", 1, new BookingNotificationRequestedV1(
            booking.Id, tenantId, booking.ClientId, "booking-rescheduled", "Booking rescheduled",
            $"Your appointment at {salon.Name} was moved to {booking.StartsAtUtc:ddd, d MMM yyyy HH:mm}.",
            client.Email, client.FullName, services.FirstOrDefault()?.Name ?? "Appointment", employee.FullName, salon.Name,
            booking.StartsAtUtc, previousStart));
        await SaveCommitAsync(transaction, cancellationToken);
        return OperationResult.Success();
    }

    public Task<OperationResult> StartAsync(Guid bookingId, CancellationToken cancellationToken) =>
        ChangeStatusAsync(bookingId, "start", null, cancellationToken);

    public Task<OperationResult> UpdateStatusAsync(Guid bookingId, string status, CancellationToken cancellationToken) =>
        ChangeStatusAsync(bookingId, status, null, cancellationToken);

    public Task<OperationResult> CompleteWithNoteAsync(Guid bookingId, string? note, CancellationToken cancellationToken) =>
        ChangeStatusAsync(bookingId, "completed", note, cancellationToken);

    public async Task<OperationResult> MarkPaidAsync(Guid bookingId, CancellationToken cancellationToken)
    {
        var tenantId = requestContext.TenantId;
        var booking = await FindBookingAsync(tenantId, bookingId, cancellationToken);
        if (booking is null) return OperationResult.Fail(OperationError.NotFound, "Booking not found.");
        try { booking.MarkAdvancePaid(); }
        catch (InvalidOperationException exception) { return OperationResult.Fail(OperationError.Validation, exception.Message); }
        outbox.Add(tenantId, "booking.advance-payment-received", 1, new BookingStatusChangedV1(booking.Id, tenantId, booking.SalonId, booking.ClientId, "AdvancePaymentReceived"));
        await db.SaveChangesAsync(cancellationToken);
        return OperationResult.Success();
    }

    private async Task<OperationResult> ChangeStatusAsync(Guid bookingId, string status, string? note, CancellationToken cancellationToken)
    {
        var tenantId = requestContext.TenantId;
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var booking = await FindBookingAsync(tenantId, bookingId, cancellationToken);
        if (booking is null) return OperationResult.Fail(OperationError.NotFound, "Booking not found.");
        try
        {
            switch (status.Trim().ToLowerInvariant())
            {
                case "start": booking.Start(); break;
                case "confirmed":
                    if (booking.AdvancePaymentRequired && booking.AdvancePaymentStatus == PaymentStatus.Pending)
                        return OperationResult.Fail(OperationError.Conflict, "Advance payment has not been received. Mark the booking as paid before confirming.");
                    booking.Confirm();
                    break;
                case "completed": booking.Complete(); await ConsumePackageAsync(booking, cancellationToken); break;
                case "noshow": booking.MarkNoShow(); await ConsumePackageAsync(booking, cancellationToken); break;
                default: return OperationResult.Fail(OperationError.Validation, "Status must be Confirmed, Completed, or NoShow.");
            }
        }
        catch (InvalidOperationException exception) { return OperationResult.Fail(OperationError.Conflict, exception.Message); }

        outbox.Add(tenantId, "booking.status-changed", 1, new BookingStatusChangedV1(booking.Id, tenantId, booking.SalonId, booking.ClientId, booking.Status.ToString()));
        if (status.Equals("noshow", StringComparison.OrdinalIgnoreCase))
            outbox.Add(tenantId, "client.no-show-recording-requested", 1, new BookingStatusChangedV1(booking.Id, tenantId, booking.SalonId, booking.ClientId, "NoShow"));
        if (!string.IsNullOrWhiteSpace(note))
            outbox.Add(tenantId, "client.booking-note-requested", 1, new ClientBookingNoteRequestedV1(
                booking.Id,
                tenantId,
                booking.ClientId,
                requestContext.UserId ?? Guid.Empty,
                $"Stylist note ({DateTime.UtcNow:yyyy-MM-dd}): {note.Trim()}"));
        await SaveCommitAsync(transaction, cancellationToken);
        return OperationResult.Success();
    }

    private Task<Booking?> FindBookingAsync(Guid tenantId, Guid bookingId, CancellationToken cancellationToken) =>
        db.Bookings.Include(item => item.Slots).SingleOrDefaultAsync(item => item.TenantId == tenantId && item.Id == bookingId, cancellationToken);

    private Task<bool> HasOverlapAsync(Guid tenantId, Guid employeeId, DateTime startsAtUtc, DateTime endsAtUtc, Guid? excludedBookingId, CancellationToken cancellationToken) =>
        db.Bookings.AnyAsync(item => item.TenantId == tenantId && item.EmployeeId == employeeId && item.Status != BookingStatus.Cancelled &&
            (!excludedBookingId.HasValue || item.Id != excludedBookingId.Value) && startsAtUtc < item.EndsAtUtc && endsAtUtc > item.StartsAtUtc, cancellationToken);

    private async Task<bool> IsPackageUsableAsync(ClientPackageProjection package, DateOnly date, CancellationToken cancellationToken)
    {
        var freezes = await db.PackageFreezes.Where(item => item.TenantId == package.TenantId && item.PackageId == package.Id).ToListAsync(cancellationToken);
        var effectiveEnd = package.ValidUntil.AddDays(freezes.Sum(item => item.DayCount));
        return package.IsActive && package.RemainingSessions > 0 && date >= package.ValidFrom && date <= effectiveEnd &&
               !freezes.Any(item => date >= item.StartsOn && date <= item.EndsOn);
    }

    private async Task ReleasePackageAsync(Booking booking, CancellationToken cancellationToken)
    {
        if (!booking.ClientPackageId.HasValue) return;
        var reservation = await db.PackageReservations.OrderByDescending(item => item.CreatedAtUtc).FirstOrDefaultAsync(item =>
            item.TenantId == booking.TenantId && item.PackageId == booking.ClientPackageId && item.BookingId == booking.Id && item.Status == PackageReservationStatus.Reserved, cancellationToken);
        if (reservation is null) return;
        reservation.Release();
        var package = await db.ClientPackages.SingleAsync(item => item.TenantId == booking.TenantId && item.Id == booking.ClientPackageId, cancellationToken);
        package.ReservedSessions = Math.Max(0, package.ReservedSessions - 1);
        outbox.Add(booking.TenantId, "client-package.booking-action", 1,
            new ClientPackageBookingActionV1(booking.Id, booking.TenantId, package.Id, DateOnly.FromDateTime(booking.StartsAtUtc), "Release"));
    }

    private async Task ConsumePackageAsync(Booking booking, CancellationToken cancellationToken)
    {
        if (!booking.ClientPackageId.HasValue) return;
        var reservation = await db.PackageReservations.OrderByDescending(item => item.CreatedAtUtc).FirstOrDefaultAsync(item =>
            item.TenantId == booking.TenantId && item.PackageId == booking.ClientPackageId && item.BookingId == booking.Id && item.Status == PackageReservationStatus.Reserved, cancellationToken);
        if (reservation is null) return;
        reservation.Consume();
        var package = await db.ClientPackages.SingleAsync(item => item.TenantId == booking.TenantId && item.Id == booking.ClientPackageId, cancellationToken);
        package.ReservedSessions = Math.Max(0, package.ReservedSessions - 1);
        package.ConsumedSessions++;
        outbox.Add(booking.TenantId, "client-package.booking-action", 1,
            new ClientPackageBookingActionV1(booking.Id, booking.TenantId, package.Id, DateOnly.FromDateTime(booking.StartsAtUtc), "Consume"));
    }

    private async Task SaveCommitAsync(Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction, CancellationToken cancellationToken)
    {
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private static BookingSource ParseSource(string? source) =>
        Enum.TryParse<BookingSource>(source, true, out var result) ? result : BookingSource.ClientPortal;

    private static DateTime NormalizeUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
