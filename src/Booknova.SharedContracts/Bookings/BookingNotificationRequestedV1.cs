using Booknova.SharedContracts.Integration;

namespace Booknova.SharedContracts.Bookings;

public sealed record BookingNotificationRequestedV1(
    Guid BookingId,
    Guid TenantId,
    Guid ClientId,
    string Template,
    string Subject,
    string Message,
    string? ClientEmail,
    string ClientName,
    string ServiceName,
    string EmployeeName,
    string SalonName,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset? PreviousStartsAtUtc = null,
    string? Reason = null,
    string? ReminderWindow = null) : IIntegrationEvent;
