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

    /// <summary>Human-readable label for a stored status; falls back to the raw value.</summary>
    public static string GetLabel(string status) =>
        Labels.TryGetValue(status, out var label) ? label : status;
}
