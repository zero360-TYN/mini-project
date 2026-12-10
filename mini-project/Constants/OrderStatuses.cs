namespace mini_project.Constants;

/// <summary>
/// Values stored in <c>ORDERS.order_status</c>. Keep this list in sync with the
/// order state machine before adding a new status.
/// </summary>
public static class OrderStatuses
{
    public const string Pending = "Pending";
    public const string Confirmed = "Confirmed";
    public const string Preparing = "Preparing";
    public const string ReadyForPickup = "ReadyForPickup";
    public const string OutForDelivery = "OutForDelivery";
    public const string Delivered = "Delivered";
    public const string Cancelled = "Cancelled";

    /// <summary>Every stored order status, in the order the kitchen moves through them.</summary>
    public static readonly IReadOnlyList<string> All =
    [
        Pending,
        Confirmed,
        Preparing,
        ReadyForPickup,
        OutForDelivery,
        Delivered,
        Cancelled,
    ];

    private static readonly IReadOnlyDictionary<string, string> Labels =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [Pending] = "Pending",
            [Confirmed] = "Confirmed",
            [Preparing] = "Preparing",
            [ReadyForPickup] = "Ready for pickup",
            [OutForDelivery] = "Out for delivery",
            [Delivered] = "Delivered",
            [Cancelled] = "Cancelled",
        };

    /// <summary>
    /// A customer may still cancel while the order is pending payment or merely
    /// confirmed. Once the kitchen starts preparing it, cancellation stops.
    /// </summary>
    public static bool IsCustomerCancellable(string status) =>
        string.Equals(status, Pending, StringComparison.Ordinal)
        || string.Equals(status, Confirmed, StringComparison.Ordinal);

    /// <summary>Human-readable label for a stored status; falls back to the raw value.</summary>
    public static string GetLabel(string status) =>
        Labels.TryGetValue(status, out var label) ? label : status;
}
