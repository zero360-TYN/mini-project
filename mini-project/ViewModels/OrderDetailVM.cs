using mini_project.Constants;

namespace mini_project.ViewModels;

/// <summary>One order with its delivery address, lines and latest payment.</summary>
public class OrderDetailVM
{
    public int OrderId { get; set; }

    /// <summary>Asia/Kuala_Lumpur time, ready for display.</summary>
    public DateTime OrderDate { get; set; }

    public string OrderStatus { get; set; } = string.Empty;

    public decimal TotalAmount { get; set; }

    public string RecipientName { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public string AddressLine { get; set; } = string.Empty;

    public string City { get; set; } = string.Empty;

    public string Postcode { get; set; } = string.Empty;

    public string State { get; set; } = string.Empty;

    public IReadOnlyList<OrderLineVM> Items { get; set; } = [];

    /// <summary>Null when the order has no payment record.</summary>
    public string? PaymentMethod { get; set; }

    public string? PaymentStatus { get; set; }

    public DateTime? PaymentDate { get; set; }

    public string? TransactionId { get; set; }

    /// <summary>Null until a delivery has been created for the order.</summary>
    public string? DeliveryStatus { get; set; }

    public string? DriverName { get; set; }

    public string? DriverPhone { get; set; }

    public string? VehicleNumber { get; set; }

    /// <summary>Asia/Kuala_Lumpur time, or null before the rider collects the order.</summary>
    public DateTime? PickupTime { get; set; }

    public bool IsAwaitingDriver =>
        string.Equals(OrderStatus, OrderStatuses.ReadyForPickup, StringComparison.Ordinal)
        && DeliveryStatus is null;

    public bool CanCancel { get; set; }

    /// <summary>
    /// True when the customer still owes money by card and may start (or retry)
    /// a Stripe Checkout Session from the order detail page.
    /// </summary>
    public bool CanPayCard =>
        string.Equals(PaymentMethod, PaymentMethods.Card, StringComparison.Ordinal)
        && string.Equals(PaymentStatus, PaymentStatuses.Pending, StringComparison.Ordinal)
        && !string.Equals(OrderStatus, OrderStatuses.Cancelled, StringComparison.Ordinal);

    public string StatusLabel => OrderStatuses.GetLabel(OrderStatus);

    public bool HasDelivery => DeliveryStatus is not null;

    public string? DeliveryStatusLabel =>
        DeliveryStatus is null ? null : DeliveryStatuses.GetLabel(DeliveryStatus);

    public string? PaymentMethodLabel => PaymentMethod is null ? null : PaymentMethods.GetLabel(PaymentMethod);

    public string? PaymentStatusLabel => PaymentStatus is null ? null : PaymentStatuses.GetLabel(PaymentStatus);
}
