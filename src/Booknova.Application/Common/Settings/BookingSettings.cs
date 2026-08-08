namespace Booknova.Application.Common.Settings;

public sealed class BookingSettings
{
    public const string SectionName = "Booking";

    public int TemporaryHoldMinutes { get; init; } = 10;
    public int MaxBookingDurationMinutes { get; init; } = 480;
}
