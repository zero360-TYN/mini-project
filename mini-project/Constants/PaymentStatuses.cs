namespace mini_project.Constants;

/// <summary>Values stored in <c>PAYMENT.payment_status</c> (docs/erd.png).</summary>
public static class PaymentStatuses
{
    public const string Pending = "Pending";
    public const string Successful = "Successful";
    public const string Cancelled = "Cancelled";

    /// <summary>Every stored payment status.</summary>
    public static readonly IReadOnlyList<string> All =
    [
        Pending,
        Successful,
        Cancelled,
    ];

    private static readonly IReadOnlyDictionary<string, string> Labels =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [Pending] = "Pending",
            [Successful] = "Successful",
            [Cancelled] = "Cancelled",
        };

    /// <summary>Human-readable label for a stored status; falls back to the raw value.</summary>
    public static string GetLabel(string status) =>
        Labels.TryGetValue(status, out var label) ? label : status;
}
