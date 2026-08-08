using Booknova.Application.Common.Interfaces;
using Booknova.Domain.WhiteLabel;
using Booknova.Infrastructure.Persistence;
using System.Globalization;
using Microsoft.EntityFrameworkCore;

namespace Booknova.Api.Endpoints;

public static class WhiteLabelEndpoints
{
    public static WebApplication MapWhiteLabelEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/white-label").WithTags("WhiteLabel").RequireAuthorization();

        group.MapGet("/settings", async (ICurrentTenantService tenant, AppDbContext db, CancellationToken ct) =>
        {
            var tid = tenant.GetTenantIdOrThrow();
            var existing = await db.WhiteLabelSettings.AsNoTracking().FirstOrDefaultAsync(x => x.TenantId == tid, ct);
            return existing is null ? Results.NotFound() : Results.Ok(existing);
        });

        group.MapGet("/settings/options", () =>
        {
            var countries = CultureInfo.GetCultures(CultureTypes.SpecificCultures)
                .Select(c => new RegionInfo(c.Name))
                .GroupBy(r => r.TwoLetterISORegionName, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .OrderBy(r => r.EnglishName)
                .Select(r => new CountryOption(r.TwoLetterISORegionName, r.EnglishName))
                .ToList();

            var currencies = CultureInfo.GetCultures(CultureTypes.SpecificCultures)
                .Select(c => new RegionInfo(c.Name))
                .GroupBy(r => r.ISOCurrencySymbol, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .Where(r => !string.IsNullOrWhiteSpace(r.ISOCurrencySymbol))
                .OrderBy(r => r.ISOCurrencySymbol)
                .Select(r => new CurrencyOption(r.ISOCurrencySymbol, r.CurrencyEnglishName))
                .ToList();

            var languages = CultureInfo.GetCultures(CultureTypes.NeutralCultures)
                .Where(c => !string.IsNullOrWhiteSpace(c.TwoLetterISOLanguageName)
                         && c.TwoLetterISOLanguageName.Length == 2
                         && c.Name != "iv")
                .GroupBy(c => c.TwoLetterISOLanguageName, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .OrderBy(c => c.EnglishName)
                .Select(c => new LanguageOption(c.TwoLetterISOLanguageName, c.EnglishName))
                .ToList();

            return Results.Ok(new WhiteLabelOptionsResponse(countries, currencies, languages));
        });

        group.MapPut("/settings", async (UpdateWhiteLabelRequest request, ICurrentTenantService tenant, AppDbContext db, CancellationToken ct) =>
        {
            var tid = tenant.GetTenantIdOrThrow();
            var existing = await db.WhiteLabelSettings.FirstOrDefaultAsync(x => x.TenantId == tid, ct);
            if (existing is null)
            {
                existing = new WhiteLabelSetting(tid);
                db.WhiteLabelSettings.Add(existing);
            }

            var country = request.DefaultCountryCode?.Trim().ToUpperInvariant() ?? "US";
            var currency = request.DefaultCurrencyCode?.Trim().ToUpperInvariant() ?? "USD";
            var languageCodes = (request.SupportedLanguagesCsv ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(x => x.ToLowerInvariant())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var validCountryCodes = CultureInfo.GetCultures(CultureTypes.SpecificCultures)
                .Select(c => new RegionInfo(c.Name).TwoLetterISORegionName)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var validCurrencies = CultureInfo.GetCultures(CultureTypes.SpecificCultures)
                .Select(c => new RegionInfo(c.Name).ISOCurrencySymbol)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var validLanguages = CultureInfo.GetCultures(CultureTypes.NeutralCultures)
                .Select(c => c.TwoLetterISOLanguageName)
                .Where(x => !string.IsNullOrWhiteSpace(x) && x.Length == 2 && x != "iv")
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            if (!validCountryCodes.Contains(country))
                return Results.BadRequest("Invalid ISO country code.");
            if (!validCurrencies.Contains(currency))
                return Results.BadRequest("Invalid ISO currency code.");
            if (languageCodes.Count == 0 || languageCodes.Any(x => !validLanguages.Contains(x)))
                return Results.BadRequest("Invalid ISO language codes.");

            existing.Update(
                request.LogoUrl,
                request.PrimaryColor,
                request.SecondaryColor,
                request.CustomDomain,
                request.HideBooknovaBranding,
                request.SyncMarketplaceBookings,
                country,
                currency,
                string.Join(',', languageCodes));
            await db.SaveChangesAsync(ct);
            return Results.Ok(existing);
        });

        return app;
    }

    public sealed record UpdateWhiteLabelRequest(
        string? LogoUrl,
        string PrimaryColor,
        string SecondaryColor,
        string? CustomDomain,
        bool HideBooknovaBranding,
        bool SyncMarketplaceBookings,
        string DefaultCountryCode,
        string DefaultCurrencyCode,
        string SupportedLanguagesCsv);
    public sealed record CountryOption(string Code, string Name);
    public sealed record CurrencyOption(string Code, string Name);
    public sealed record LanguageOption(string Code, string Name);
    public sealed record WhiteLabelOptionsResponse(
        List<CountryOption> Countries,
        List<CurrencyOption> Currencies,
        List<LanguageOption> Languages);
}
