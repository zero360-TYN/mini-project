namespace mini_project.ViewModels;

/// <summary>One line of the shopping cart, priced at the current menu price.</summary>
public class CartItemVM
{
    public int CartItemId { get; set; }

    public int ProductId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    /// <summary>File name under wwwroot/images.</summary>
    public string ProductImage { get; set; } = string.Empty;

    public decimal UnitPrice { get; set; }

    public int Quantity { get; set; }

    public decimal Subtotal { get; set; }

    public int StockQuantity { get; set; }

    public bool IsAvailable { get; set; }

    public string ImagePath => string.IsNullOrWhiteSpace(ProductImage) ? "logo.png" : ProductImage;

    public bool CanDecrease => Quantity > 1;

    public bool CanIncrease => IsAvailable && Quantity < StockQuantity;
}
