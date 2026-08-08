using Booknova.SharedKernel;

namespace Booknova.Domain.WhiteLabel;

public class WhiteLabelSetting : TenantAggregateRoot
{
    public string? LogoUrl { get; private set; }
    public string PrimaryColor { get; private set; } = "#1E1B4B";
    public string SecondaryColor { get; private set; } = "#7C3AED";
    public string? CustomDomain { get; private set; }
    public bool HideBooknovaBranding { get; private set; }
    public bool SyncMarketplaceBookings { get; private set; }
    public string DefaultCountryCode { get; private set; } = "US";
    public string DefaultCurrencyCode { get; private set; } = "USD";
    public string SupportedLanguagesCsv { get; private set; } = "en";

    protected WhiteLabelSetting() { }

    public WhiteLabelSetting(Guid tenantId) : base(tenantId) { }

    public void Update(
        string? logoUrl,
        string primaryColor,
        string secondaryColor,
        string? customDomain,
        bool hideBranding,
        bool syncMarketplace,
        string defaultCountryCode,
        string defaultCurrencyCode,
        string supportedLanguagesCsv)
    {
        LogoUrl = logoUrl;
        PrimaryColor = primaryColor;
        SecondaryColor = secondaryColor;
        CustomDomain = customDomain;
        HideBooknovaBranding = hideBranding;
        SyncMarketplaceBookings = syncMarketplace;
        DefaultCountryCode = string.IsNullOrWhiteSpace(defaultCountryCode) ? "US" : defaultCountryCode.Trim().ToUpperInvariant();
        DefaultCurrencyCode = string.IsNullOrWhiteSpace(defaultCurrencyCode) ? "USD" : defaultCurrencyCode.Trim().ToUpperInvariant();
        SupportedLanguagesCsv = string.IsNullOrWhiteSpace(supportedLanguagesCsv) ? "en" : supportedLanguagesCsv.Trim();
        SetUpdatedAt();
    }
}
