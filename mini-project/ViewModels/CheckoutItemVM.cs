namespace mini_project.ViewModels;

/// <summary>One cart line shown on the checkout page, priced at the current menu price.</summary>
public class CheckoutItemVM
{
    public int ProductId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal Subtotal { get; set; }
}
