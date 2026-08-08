using Booknova.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Stripe;
using Stripe.Checkout;

namespace Booknova.Infrastructure.Billing;

public sealed class StripeService(
    IOptions<StripeSettings> options,
    ILogger<StripeService> logger) : IStripeService
{
    private readonly StripeSettings _settings = options.Value;

    public async Task<string> CreateCustomerAsync(Guid tenantId, string name, string email, CancellationToken ct = default)
    {
        var service = new CustomerService();
        var customer = await service.CreateAsync(new CustomerCreateOptions
        {
            Name = name,
            Email = email,
            Metadata = new Dictionary<string, string> { ["tenantId"] = tenantId.ToString() }
        }, cancellationToken: ct);

        logger.LogInformation("Stripe customer {CustomerId} created for tenant {TenantId}", customer.Id, tenantId);
        return customer.Id;
    }

    public async Task<string> CreateCheckoutSessionAsync(
        string stripeCustomerId,
        string priceId,
        Guid tenantId,
        string successUrl,
        string cancelUrl,
        CancellationToken ct = default)
    {
        var service = new SessionService();
        var session = await service.CreateAsync(new SessionCreateOptions
        {
            Customer = stripeCustomerId,
            Mode = "subscription",
            LineItems =
            [
                new SessionLineItemOptions
                {
                    Price = priceId,
                    Quantity = 1
                }
            ],
            SuccessUrl = successUrl,
            CancelUrl = cancelUrl,
            Metadata = new Dictionary<string, string> { ["tenantId"] = tenantId.ToString() },
            AllowPromotionCodes = true
        }, cancellationToken: ct);

        return session.Url;
    }

    public async Task<string> CreatePortalSessionAsync(string stripeCustomerId, string returnUrl, CancellationToken ct = default)
    {
        var service = new Stripe.BillingPortal.SessionService();
        var session = await service.CreateAsync(new Stripe.BillingPortal.SessionCreateOptions
        {
            Customer = stripeCustomerId,
            ReturnUrl = returnUrl
        }, cancellationToken: ct);

        return session.Url;
    }
}
