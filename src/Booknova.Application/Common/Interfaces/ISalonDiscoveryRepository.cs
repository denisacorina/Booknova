namespace Booknova.Application.Common.Interfaces;

public interface ISalonDiscoveryRepository
{
    Task<IList<SalonDiscoveryItem>> GetDiscoveryDataAsync(CancellationToken ct = default);
}

public sealed record SalonDiscoveryItem(
    Guid Id,
    string Name,
    string? LogoUrl,
    IList<DiscoveryLocationInfo> Locations,
    IList<DiscoveryServiceInfo> Services,
    int ReviewCount,
    double AverageRating,
    string[] Amenities,
    string[] Languages,
    bool HasAvailabilityToday,
    bool HasAvailabilityNow);

public sealed record DiscoveryLocationInfo(
    Guid Id,
    string? Name,
    bool IsMainLocation,
    string? City,
    string? Country,
    decimal? Latitude,
    decimal? Longitude,
    IList<DiscoveryWorkingHoursInfo> WorkingHours);

public sealed record DiscoveryWorkingHoursInfo(
    DayOfWeek Day,
    bool IsOpen,
    TimeOnly OpensAt,
    TimeOnly ClosesAt);

public sealed record DiscoveryServiceInfo(
    Guid Id,
    string Name,
    string Category,
    int DurationMinutes,
    decimal Price);
