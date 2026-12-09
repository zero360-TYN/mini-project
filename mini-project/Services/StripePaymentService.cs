using System.Globalization;
using Stripe;
using Stripe.Checkout;

namespace mini_project.Services;

public sealed class StripePaymentService : IStripePaymentService
{
    private const string PlaceholderApiKey = "your_key";
    private const string CheckoutModePayment = "payment";
    private const string CheckoutCurrency = "myr";
    private const string CheckoutSessionIdPlaceholder = "{CHECKOUT_SESSION_ID}";
    private const long WebhookToleranceSeconds = 300;

    private readonly string? _secretKey;
    private readonly string? _webhookSecret;

    public StripePaymentService(IConfiguration configuration)
    {
        // Stripe:SecretKey is the preferred setting; StripeAPI is the legacy key
        // that older local appsettings files may still contain.
        _secretKey = FirstConfiguredValue(
            configuration["Stripe:SecretKey"],
            configuration["StripeAPI"]);

        _webhookSecret = FirstConfiguredValue(configuration["Stripe:WebhookSecret"]);
    }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_secretKey);

    public bool IsWebhookConfigured => !string.IsNullOrWhiteSpace(_webhookSecret);

    public async Task<Session> CreateCheckoutSessionAsync(
        int orderId,
        decimal amount,
        string successUrl,
        string cancelUrl,
        string? customerEmail,
        CancellationToken ct)
    {
        var secretKey = _secretKey
            ?? throw new InvalidOperationException("Stripe is not configured.");

        if (amount <= 0)
        {
            throw new InvalidOperationException("Stripe cannot charge a non-positive amount.");
        }

        // Stripe expects the smallest currency unit; MYR has two decimal places.
        var amountInSen = checked((long)decimal.Round(
            amount * 100m,
            0,
            MidpointRounding.AwayFromZero));

        var orderReference = orderId.ToString(CultureInfo.InvariantCulture);

        var options = new SessionCreateOptions
        {
            Mode = CheckoutModePayment,
            AllowedPaymentMethodTypes = ["card"],
            ClientReferenceId = orderReference,
            CustomerEmail = string.IsNullOrWhiteSpace(customerEmail) ? null : customerEmail,
            SuccessUrl = AppendSessionIdPlaceholder(successUrl),
            CancelUrl = cancelUrl,
            LineItems =
            [
                new SessionLineItemOptions
                {
                    Quantity = 1,
                    PriceData = new SessionLineItemPriceDataOptions
                    {
                        Currency = CheckoutCurrency,
                        UnitAmount = amountInSen,
                        ProductData = new SessionLineItemPriceDataProductDataOptions
                        {
                            Name = $"Honkai Star food order #{orderReference}",
                        },
                    },
                },
            ],
            Metadata = new Dictionary<string, string>
            {
                ["order_id"] = orderReference,
            },
        };

        var service = new SessionService();

        return await service.CreateAsync(
            options,
            new RequestOptions { ApiKey = secretKey },
            ct);
    }

    public async Task<Session> GetCheckoutSessionAsync(string sessionId, CancellationToken ct)
    {
        var secretKey = _secretKey
            ?? throw new InvalidOperationException("Stripe is not configured.");

        var service = new SessionService();

        return await service.GetAsync(
            sessionId,
            null,
            new RequestOptions { ApiKey = secretKey },
            ct);
    }

    public Event ConstructWebhookEvent(string json, string signature)
    {
        var webhookSecret = _webhookSecret
            ?? throw new InvalidOperationException("Stripe webhook is not configured.");

        return EventUtility.ConstructEvent(
            json,
            signature,
            webhookSecret,
            WebhookToleranceSeconds,
            throwOnApiVersionMismatch: false);
    }

    private static string AppendSessionIdPlaceholder(string successUrl)
    {
        var separator = successUrl.Contains('?', StringComparison.Ordinal) ? '&' : '?';
        return $"{successUrl}{separator}session_id={CheckoutSessionIdPlaceholder}";
    }

    private static string? FirstConfiguredValue(params string?[] values)
    {
        foreach (var value in values)
        {
            if (!string.IsNullOrWhiteSpace(value)
                && !string.Equals(value, PlaceholderApiKey, StringComparison.OrdinalIgnoreCase))
            {
                return value.Trim();
            }
        }

        return null;
    }
}
