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

    public bool CanCancel { get; set; }

    public string StatusLabel => OrderStatuses.GetLabel(OrderStatus);

    public string? PaymentMethodLabel => PaymentMethod is null ? null : PaymentMethods.GetLabel(PaymentMethod);

    public string? PaymentStatusLabel => PaymentStatus is null ? null : PaymentStatuses.GetLabel(PaymentStatus);
}
