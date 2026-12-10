using Stripe;
using Stripe.Checkout;

namespace mini_project.Services;

/// <summary>
/// Thin wrapper around Stripe Checkout. Only card payments go through Stripe;
/// cash on delivery never touches this service.
/// </summary>
public interface IStripePaymentService
{
    /// <summary>False when no secret key is configured, so checkout can fail gracefully.</summary>
    bool IsConfigured { get; }

    bool IsWebhookConfigured { get; }

    /// <summary>
    /// Creates a hosted Stripe Checkout Session and returns it. The caller redirects
    /// the browser to <see cref="Session.Url"/>.
    /// </summary>
    Task<Session> CreateCheckoutSessionAsync(
        int orderId,
        decimal amount,
        string successUrl,
        string cancelUrl,
        string? customerEmail,
        CancellationToken ct);

    Task<Session> GetCheckoutSessionAsync(string sessionId, CancellationToken ct);

    Event ConstructWebhookEvent(string json, string signature);
}
