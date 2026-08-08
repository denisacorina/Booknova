namespace Booknova.Application.Common.Interfaces;

public interface IStripeService
{
    Task<string> CreateCustomerAsync(Guid tenantId, string name, string email, CancellationToken ct = default);
    Task<string> CreateCheckoutSessionAsync(
        string stripeCustomerId,
        string priceId,
        Guid tenantId,
        string successUrl,
        string cancelUrl,
        CancellationToken ct = default);
    Task<string> CreatePortalSessionAsync(string stripeCustomerId, string returnUrl, CancellationToken ct = default);
}
