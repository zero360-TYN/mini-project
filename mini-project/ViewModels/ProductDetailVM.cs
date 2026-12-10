namespace mini_project.ViewModels;

/// <summary>A single dish with its price, stock and category.</summary>
public class ProductDetailVM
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

    public int CategoryId { get; set; }

    public string CategoryName { get; set; } = string.Empty;

    public string CategoryDescription { get; set; } = string.Empty;

    public string ImagePath => string.IsNullOrWhiteSpace(ProductImage) ? "logo.png" : ProductImage;

    public bool CanAdd => Availability && StockQuantity > 0;

    public bool IsLowStock => CanAdd && StockQuantity <= LowStockThreshold;

    /// <summary>Upper bound for the quantity picker, capped for sanity.</summary>
    public int MaxOrderQuantity => Math.Clamp(StockQuantity, 1, 99);

    public List<ReviewItemVM> Reviews { get; set; } = new();

    public List<int> EligibleOrderIds { get; set; } = new();
}
