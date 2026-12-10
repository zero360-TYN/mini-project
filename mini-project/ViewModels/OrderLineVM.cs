namespace mini_project.ViewModels;

/// <summary>One purchased line of an order, with the price charged at order time.</summary>
public class OrderLineVM
{
    public string ProductName { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal Subtotal { get; set; }
}
