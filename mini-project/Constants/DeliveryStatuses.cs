namespace mini_project.Constants;

/// <summary>
/// Values stored in <c>DELIVERY.delivery_status</c>. A delivery is active from
/// the moment a driver is assigned until the order is delivered or cancelled.
/// </summary>
public static class DeliveryStatuses
{
    public const string Pending = "Pending";
    public const string Assigned = "Assigned";
    public const string PickedUp = "PickedUp";
    public const string InTransit = "InTransit";
    public const string Delivered = "Delivered";
    public const string Cancelled = "Cancelled";

    /// <summary>
    /// Statuses that keep a driver busy. A driver with none of these can be
    /// assigned to the next order that becomes ready for pickup.
    /// </summary>
    public static readonly string[] ActiveStatuses =
    [
        Pending,
        Assigned,
        PickedUp,
        InTransit,
    ];

    private static readonly IReadOnlyDictionary<string, string> Labels =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [Pending] = "Awaiting rider",
            [Assigned] = "Rider assigned",
            [PickedUp] = "Picked up",
            [InTransit] = "On the way",
            [Delivered] = "Delivered",
            [Cancelled] = "Cancelled",
        };

    /// <summary>Human-readable label for a stored status; falls back to the raw value.</summary>
    public static string GetLabel(string status) =>
        Labels.TryGetValue(status, out var label) ? label : status;
}
