using mini_project.Constants;

namespace mini_project.ViewModels;

/// <summary>
/// One order on the customer's delivery dashboard: order status plus the rider
/// and delivery state when a delivery exists.
/// </summary>
public class OrderOverviewItemVM
{
    public int OrderId { get; set; }

    /// <summary>Asia/Kuala_Lumpur time, ready for display.</summary>
    public DateTime OrderDate { get; set; }

    public string OrderStatus { get; set; } = string.Empty;

    public int ItemCount { get; set; }

    public decimal TotalAmount { get; set; }

    /// <summary>Null until a delivery has been created for the order.</summary>
    public string? DeliveryStatus { get; set; }

    public string? DriverName { get; set; }

    public string? DriverPhone { get; set; }

    public string? VehicleNumber { get; set; }

    /// <summary>Asia/Kuala_Lumpur time, or null before the rider collects the order.</summary>
    public DateTime? PickupTime { get; set; }

    public string StatusLabel => OrderStatuses.GetLabel(OrderStatus);

    /// <summary>CSS modifier suffix used by the status pill.</summary>
    public string StatusTone => OrderStatus switch
    {
        OrderStatuses.Pending => "pending",
        OrderStatuses.Confirmed => "confirmed",
        OrderStatuses.Preparing => "preparing",
        OrderStatuses.ReadyForPickup => "ready",
        OrderStatuses.OutForDelivery => "transit",
        OrderStatuses.Delivered => "done",
        OrderStatuses.Cancelled => "cancelled",
        _ => "pending",
    };

    /// <summary>1-based step on the five-step order timeline; 0 when cancelled.</summary>
    public int ProgressStep => OrderStatus switch
    {
        OrderStatuses.Pending or OrderStatuses.Confirmed => 1,
        OrderStatuses.Preparing => 2,
        OrderStatuses.ReadyForPickup => 3,
        OrderStatuses.OutForDelivery => 4,
        OrderStatuses.Delivered => 5,
        _ => 0,
    };

    public bool IsCancelled =>
        string.Equals(OrderStatus, OrderStatuses.Cancelled, StringComparison.Ordinal);

    public bool HasDelivery => !string.IsNullOrWhiteSpace(DeliveryStatus);

    public string? DeliveryStatusLabel =>
        HasDelivery ? DeliveryStatuses.GetLabel(DeliveryStatus!) : null;

    /// <summary>Ready for pickup but no rider could be assigned yet.</summary>
    public bool IsAwaitingDriver =>
        string.Equals(OrderStatus, OrderStatuses.ReadyForPickup, StringComparison.Ordinal)
        && !HasDelivery;

    public string? DeliveryNote => DeliveryStatus switch
    {
        DeliveryStatuses.Assigned => "Rider assigned and heading to the kitchen.",
        DeliveryStatuses.PickedUp => "Your order has been collected.",
        DeliveryStatuses.InTransit => "Your order is on the way to you.",
        DeliveryStatuses.Delivered => "Delivered to your address.",
        DeliveryStatuses.Cancelled => "This delivery was cancelled.",
        _ => null,
    };
}
