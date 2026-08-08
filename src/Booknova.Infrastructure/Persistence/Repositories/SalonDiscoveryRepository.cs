using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Employees;
using Microsoft.EntityFrameworkCore;

namespace Booknova.Infrastructure.Persistence.Repositories;

public class SalonDiscoveryRepository(AppDbContext db) : ISalonDiscoveryRepository
{
    public async Task<IList<SalonDiscoveryItem>> GetDiscoveryDataAsync(CancellationToken ct = default)
    {
        var salons = await db.Salons
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(s => s.Locations)
                .ThenInclude(l => l.WorkingHours)
            .ToListAsync(ct);

        var services = await db.Services
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(s => s.IsActive)
            .ToListAsync(ct);

        var categories = await db.ServiceCategories
            .IgnoreQueryFilters()
            .AsNoTracking()
            .ToDictionaryAsync(c => c.Id, c => c.Name, ct);

        var reviews = await db.Reviews
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(r => !r.IsHidden)
            .ToListAsync(ct);

        var employees = await db.Employees
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(e => e.IsActive)
            .ToListAsync(ct);

        var employeeIds = employees.Select(e => e.Id).ToList();

        var schedules = await db.EmployeeSchedules
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(s => employeeIds.Contains(s.EmployeeId))
            .ToListAsync(ct);

        var holidays = await db.Holidays
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(h => employeeIds.Contains(h.EmployeeId))
            .ToListAsync(ct);

        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(now);
        var nowTime = TimeOnly.FromDateTime(now);

        return salons.Select(salon =>
        {
            var salonReviews = reviews.Where(r => r.SalonId == salon.Id).ToList();
            var avgRating = salonReviews.Count == 0
                ? 0.0
                : Math.Round(salonReviews.Average(r => (double)r.Rating), 2);

            var salonEmployeeIds = employees
                .Where(e => e.SalonId == salon.Id)
                .Select(e => e.Id)
                .ToHashSet();

            var schedulesToday = schedules
                .Where(s => salonEmployeeIds.Contains(s.EmployeeId) && s.Day == now.DayOfWeek)
                .ToList();

            var holidayEmployeeIds = holidays
                .Where(h => salonEmployeeIds.Contains(h.EmployeeId) && h.Date == today)
                .Select(h => h.EmployeeId)
                .ToHashSet();

            var hasAvailabilityToday = schedulesToday.Any(s => !holidayEmployeeIds.Contains(s.EmployeeId));
            var hasAvailabilityNow = schedulesToday.Any(s =>
                !holidayEmployeeIds.Contains(s.EmployeeId)
                && s.StartsAt <= nowTime
                && s.EndsAt >= nowTime);

            var countries = salon.Locations
                .Select(l => l.Address.Country ?? string.Empty)
                .ToList();

            var amenities = BuildAmenities(salon, services, categories, avgRating);
            var languages = BuildLanguages(countries);

            var locations = salon.Locations.Select(l => new DiscoveryLocationInfo(
                l.Id, l.Name, l.IsMainLocation,
                l.Address.City, l.Address.Country,
                l.Latitude, l.Longitude,
                l.WorkingHours.Select(wh => new DiscoveryWorkingHoursInfo(
                    wh.Day, wh.IsOpen, wh.OpensAt, wh.ClosesAt))
                    .OrderBy(wh => wh.Day).ToList())).ToList();

            var salonServices = services
                .Where(s => s.SalonId == salon.Id)
                .Select(s => new DiscoveryServiceInfo(
                    s.Id, s.Name,
                    categories.TryGetValue(s.CategoryId, out var cn) ? cn : "General",
                    s.Duration.Minutes,
                    s.Price.Amount))
                .ToList();

            return new SalonDiscoveryItem(
                salon.Id, salon.Name, salon.LogoUrl,
                locations, salonServices,
                salonReviews.Count, avgRating,
                amenities, languages,
                hasAvailabilityToday, hasAvailabilityNow);
        }).ToList();
    }

    private static string[] BuildAmenities(
        Domain.Salons.Salon salon,
        IList<Domain.Services.Service> services,
        Dictionary<Guid, string> categories,
        double avgRating)
    {
        var list = new List<string> { "Wi-Fi" };
        if (salon.Locations.Count > 1) list.Add("Parking");
        if (avgRating >= 4.7) list.Add("Premium");
        if (services.Any(s => s.SalonId == salon.Id &&
            (s.Name.Contains("kids", StringComparison.OrdinalIgnoreCase) ||
             (categories.TryGetValue(s.CategoryId, out var cn) &&
              cn.Contains("kids", StringComparison.OrdinalIgnoreCase)))))
            list.Add("Family Friendly");
        return [.. list.Distinct()];
    }

    private static string[] BuildLanguages(IList<string> countries)
    {
        var list = new List<string> { "English" };
        if (countries.Any(c =>
            c.Contains("Mold", StringComparison.OrdinalIgnoreCase) ||
            c.Contains("Roman", StringComparison.OrdinalIgnoreCase)))
            list.Add("Romanian");
        if (countries.Any(c =>
            c.Contains("Mold", StringComparison.OrdinalIgnoreCase) ||
            c.Contains("Ukr", StringComparison.OrdinalIgnoreCase)))
            list.Add("Russian");
        return [.. list.Distinct()];
    }
}
