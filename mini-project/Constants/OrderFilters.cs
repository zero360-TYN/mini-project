namespace mini_project.Constants;

/// <summary>
/// Filters for the customer's delivery dashboard. The default view excludes
/// finished orders; delivered and cancelled orders are opened explicitly.
/// </summary>
public static class OrderFilters
{
    public const string Active = "active";
    public const string Delivered = "delivered";
    public const string Cancelled = "cancelled";
    public const string All = "all";

    public static readonly string[] Values =
    [
        Active,
        Delivered,
        Cancelled,
        All,
    ];

    private static readonly string[] ActiveStatuses =
    [
        OrderStatuses.Pending,
        OrderStatuses.Confirmed,
        OrderStatuses.Preparing,
        OrderStatuses.ReadyForPickup,
        OrderStatuses.OutForDelivery,
    ];

    /// <summary>Maps a query-string value to a known filter, defaulting to active.</summary>
    public static string Normalize(string? filter) =>
        Values.FirstOrDefault(value => string.Equals(value, filter, StringComparison.OrdinalIgnoreCase))
        ?? Active;

    /// <summary>
    /// Order statuses included by a filter. An empty array means no status
    /// restriction (the "all" filter).
    /// </summary>
    public static string[] StatusesFor(string filter) => Normalize(filter) switch
    {
        Delivered => [OrderStatuses.Delivered],
        Cancelled => [OrderStatuses.Cancelled],
        All => [],
        _ => ActiveStatuses,
    };

    public static string GetLabel(string filter) => Normalize(filter) switch
    {
        Delivered => "Delivered",
        Cancelled => "Cancelled",
        All => "All orders",
        _ => "In progress",
    };
}
