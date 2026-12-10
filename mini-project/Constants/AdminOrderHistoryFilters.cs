namespace mini_project.Constants;

/// <summary>
/// Filters for the admin order history. History contains finished orders only:
/// delivered and cancelled orders, including delivered orders whose cash payment
/// is still being collected.
/// </summary>
public static class AdminOrderHistoryFilters
{
    public const string All = "all";
    public const string Delivered = "delivered";
    public const string Cancelled = "cancelled";

    public static readonly string[] Values =
    [
        All,
        Delivered,
        Cancelled,
    ];

    /// <summary>Maps a query-string value to a known filter, defaulting to all history.</summary>
    public static string Normalize(string? filter) =>
        Values.FirstOrDefault(value => string.Equals(value, filter, StringComparison.OrdinalIgnoreCase))
        ?? All;

    /// <summary>Order statuses included by a history filter.</summary>
    public static string[] StatusesFor(string filter) => Normalize(filter) switch
    {
        Delivered => [OrderStatuses.Delivered],
        Cancelled => [OrderStatuses.Cancelled],
        _ => [OrderStatuses.Delivered, OrderStatuses.Cancelled],
    };

    public static string GetLabel(string filter) => Normalize(filter) switch
    {
        Delivered => "Delivered",
        Cancelled => "Cancelled",
        _ => "All history",
    };
}
