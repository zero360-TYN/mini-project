using mini_project.Constants;

namespace mini_project.ViewModels;

/// <summary>One finished order on the admin order-history page.</summary>
public class AdminOrderHistoryItemVM
{
    public int OrderId { get; set; }

    /// <summary>Asia/Kuala_Lumpur time, ready for display.</summary>
    public DateTime OrderDate { get; set; }

    public string CustomerName { get; set; } = string.Empty;

    public string CustomerEmail { get; set; } = string.Empty;

    public int ItemCount { get; set; }

    public decimal TotalAmount { get; set; }

    public string OrderStatus { get; set; } = string.Empty;

    /// <summary>Null when the order has no payment record.</summary>
    public string? PaymentMethod { get; set; }

    public string? PaymentStatus { get; set; }

    /// <summary>Asia/Kuala_Lumpur time, or null before a successful payment.</summary>
    public DateTime? PaymentDate { get; set; }

    /// <summary>Null when no driver was assigned.</summary>
    public string? DeliveryStatus { get; set; }

    public string? DriverName { get; set; }

    /// <summary>Asia/Kuala_Lumpur time, or null before the order was delivered.</summary>
    public DateTime? DeliveredTime { get; set; }

    public string OrderStatusLabel => OrderStatuses.GetLabel(OrderStatus);

    public string? PaymentMethodLabel =>
        PaymentMethod is null ? null : PaymentMethods.GetLabel(PaymentMethod);

    public string? PaymentStatusLabel =>
        PaymentStatus is null ? null : PaymentStatuses.GetLabel(PaymentStatus);

    public string? DeliveryStatusLabel =>
        DeliveryStatus is null ? null : DeliveryStatuses.GetLabel(DeliveryStatus);

    public bool HasDelivery => DeliveryStatus is not null;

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

    public string DeliveryTone => DeliveryStatus switch
    {
        DeliveryStatuses.Pending => "pending",
        DeliveryStatuses.Assigned => "ready",
        DeliveryStatuses.PickedUp or DeliveryStatuses.InTransit => "transit",
        DeliveryStatuses.Delivered => "done",
        DeliveryStatuses.Cancelled => "cancelled",
        _ => "pending",
    };
}
