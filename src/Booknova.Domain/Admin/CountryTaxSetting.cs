using Booknova.SharedKernel;

namespace Booknova.Domain.Admin;

public class CountryTaxSetting : BaseEntity
{
    public string CountryCode { get; private set; } = string.Empty;
    public string CountryName { get; private set; } = string.Empty;
    public string CurrencyCode { get; private set; } = "EUR";
    public decimal TaxPercent { get; private set; }
    public bool IsActive { get; private set; }

    protected CountryTaxSetting() { }

    public CountryTaxSetting(string countryCode, string countryName, string currencyCode, decimal taxPercent, bool isActive)
    {
        CountryCode = countryCode;
        CountryName = countryName;
        CurrencyCode = currencyCode;
        TaxPercent = taxPercent;
        IsActive = isActive;
    }

    public void Update(string countryName, string currencyCode, decimal taxPercent, bool isActive)
    {
        CountryName = countryName;
        CurrencyCode = currencyCode;
        TaxPercent = taxPercent;
        IsActive = isActive;
        SetUpdatedAt();
    }
}
