namespace mini_project.Constants;

/// <summary>Values stored in <c>PAYMENT.payment_method</c>.</summary>
public static class PaymentMethods
{
    public const string CashOnDelivery = "CashOnDelivery";
    public const string Card = "Card";

    /// <summary>
    /// No longer offered at checkout, but older PAYMENT rows still store it, so
    /// it keeps a readable label instead of showing the raw value.
    /// </summary>
    private const string LegacyOnlineBanking = "OnlineBanking";

    /// <summary>Every method the checkout page accepts, in display order.</summary>
    public static readonly IReadOnlyList<string> All = [CashOnDelivery, Card];

    /// <summary>
    /// Stripe's minimum charge for a card payment in MYR is RM 2.00. Orders below
    /// that total cannot use the hosted card checkout.
    /// </summary>
    public const decimal MinimumCardAmount = 2.00m;

    public static bool IsCardAmountAllowed(decimal amount) => amount >= MinimumCardAmount;

    public static bool IsSupported(string? method) =>
        method is CashOnDelivery or Card;

    public static string GetLabel(string method) => method switch
    {
        CashOnDelivery => "Cash on delivery",
        Card => "Card",
        LegacyOnlineBanking => "Online banking",
        _ => method,
    };

    public static string GetDescription(string method) => method switch
    {
        CashOnDelivery => "Pay the rider when your food arrives.",
        Card => "Pay with a Visa or Mastercard (order total at least RM 2.00).",
        _ => string.Empty,
    };
}
