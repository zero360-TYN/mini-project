using mini_project.Constants;

namespace mini_project.ViewModels;

/// <summary>One row of the "my orders" list.</summary>
public class OrderHistoryItemVM
{
    public int OrderId { get; set; }

    /// <summary>Asia/Kuala_Lumpur time, ready for display.</summary>
    public DateTime OrderDate { get; set; }

    public string OrderStatus { get; set; } = string.Empty;

    public int ItemCount { get; set; }

    public decimal TotalAmount { get; set; }

    public string StatusLabel => OrderStatuses.GetLabel(OrderStatus);
}
