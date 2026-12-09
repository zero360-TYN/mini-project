namespace mini_project.Constants;

/// <summary>Values stored in <c>PAYMENT.payment_method</c>.</summary>
public static class PaymentMethods
{
    public const string CashOnDelivery = "CashOnDelivery";
    public const string OnlineBanking = "OnlineBanking";
    public const string Card = "Card";

    /// <summary>Every method the checkout page accepts, in display order.</summary>
    public static readonly IReadOnlyList<string> All = [CashOnDelivery, OnlineBanking, Card];

    public static bool IsSupported(string? method) =>
        method is CashOnDelivery or OnlineBanking or Card;

    public static string GetLabel(string method) => method switch
    {
        CashOnDelivery => "Cash on delivery",
        OnlineBanking => "Online banking",
        Card => "Card",
        _ => method,
    };

    public static string GetDescription(string method) => method switch
    {
        CashOnDelivery => "Pay the rider when your food arrives.",
        OnlineBanking => "Transfer with FPX from your bank account.",
        Card => "Pay with a Visa or Mastercard.",
        _ => string.Empty,
    };
}
