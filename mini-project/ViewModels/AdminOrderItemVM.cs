using mini_project.Constants;

namespace mini_project.ViewModels;

/// <summary>One order row on the admin order-management page.</summary>
public class AdminOrderItemVM
{
    public int OrderId { get; set; }

    /// <summary>Asia/Kuala_Lumpur time, ready for display.</summary>
    public DateTime OrderDate { get; set; }

    public string CustomerName { get; set; } = string.Empty;

    public string CustomerEmail { get; set; } = string.Empty;

    public decimal TotalAmount { get; set; }

    public string OrderStatus { get; set; } = string.Empty;

    /// <summary>Null when the order has no payment record.</summary>
    public string? PaymentMethod { get; set; }

    public string? PaymentStatus { get; set; }

    /// <summary>Asia/Kuala_Lumpur time, or null while no successful payment exists.</summary>
    public DateTime? PaymentDate { get; set; }

    /// <summary>Null until an admin assigns a driver.</summary>
    public string? DeliveryStatus { get; set; }

    public string? DriverName { get; set; }

    public string? DriverPhone { get; set; }

    public string? VehicleNumber { get; set; }

    /// <summary>Asia/Kuala_Lumpur time, or null before the rider collects the order.</summary>
    public DateTime? PickupTime { get; set; }

    public string OrderStatusLabel => OrderStatuses.GetLabel(OrderStatus);

    public string? PaymentMethodLabel =>
        PaymentMethod is null ? null : PaymentMethods.GetLabel(PaymentMethod);

    public string? PaymentStatusLabel =>
        PaymentStatus is null ? null : PaymentStatuses.GetLabel(PaymentStatus);

    /// <summary>
    /// Only cash on delivery is collected and recorded by an admin. Card payment
    /// state belongs to Stripe, so the form keeps it read-only.
    /// </summary>
    public bool CanEditPayment =>
        PaymentMethod is not null
        && string.Equals(PaymentMethod, PaymentMethods.CashOnDelivery, StringComparison.Ordinal);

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

    public bool HasDelivery => DeliveryStatus is not null;

    public string? DeliveryStatusLabel =>
        DeliveryStatus is null ? null : DeliveryStatuses.GetLabel(DeliveryStatus);

    public string DeliveryTone => DeliveryStatus switch
    {
        DeliveryStatuses.Pending => "pending",
        DeliveryStatuses.Assigned => "ready",
        DeliveryStatuses.PickedUp or DeliveryStatuses.InTransit => "transit",
        DeliveryStatuses.Delivered => "done",
        DeliveryStatuses.Cancelled => "cancelled",
        _ => "pending",
    };

    /// <summary>The order is ready and still waiting for an admin to pick a driver.</summary>
    public bool NeedsDriverAssignment =>
        string.Equals(OrderStatus, OrderStatuses.ReadyForPickup, StringComparison.Ordinal)
        && !HasDelivery;

    /// <summary>Explains why the dispatch form is not available for this order.</summary>
    public string DeliveryHint => OrderStatus switch
    {
        OrderStatuses.Delivered => "This order has already been delivered.",
        OrderStatuses.Cancelled => "This order was cancelled, so no driver is assigned.",
        _ => "Driver assignment becomes available when the order is ready for pickup.",
    };
}
