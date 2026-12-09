namespace mini_project.ViewModels;

/// <summary>One dish card on the menu page.</summary>
public class MenuItemVM
{
    public int ProductId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public decimal Price { get; set; }

    /// <summary>File name under wwwroot/images.</summary>
    public string ProductImage { get; set; } = string.Empty;

    public int StockQuantity { get; set; }

    public int LowStockThreshold { get; set; }

    public bool Availability { get; set; }

    public string CategoryName { get; set; } = string.Empty;

    public string ImagePath => string.IsNullOrWhiteSpace(ProductImage) ? "logo.png" : ProductImage;

    public bool CanAdd => Availability && StockQuantity > 0;

    public bool IsLowStock => CanAdd && StockQuantity <= LowStockThreshold;
}
