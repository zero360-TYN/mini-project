namespace mini_project.ViewModels;

/// <summary>One dish row on the admin menu-management page.</summary>
public class AdminMenuItemVM
{
    public int ProductId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public decimal Price { get; set; }

    /// <summary>File name under wwwroot/images.</summary>
    public string ProductImage { get; set; } = string.Empty;

    public int StockQuantity { get; set; }

    public int LowStockThreshold { get; set; }

    /// <summary>False hides the dish from the storefront without deleting it.</summary>
    public bool Availability { get; set; }

    public int CategoryId { get; set; }

    public string CategoryName { get; set; } = string.Empty;

    /// <summary>Order lines that reference this dish; any of them blocks deletion.</summary>
    public int OrderedItemCount { get; set; }

    public int ReviewCount { get; set; }

    /// <summary>Customers currently holding this dish in a cart.</summary>
    public int CartItemCount { get; set; }

    public string ImagePath => string.IsNullOrWhiteSpace(ProductImage) ? "logo.png" : ProductImage;

    public bool CanOrder => Availability && StockQuantity > 0;

    public bool IsLowStock => CanOrder && StockQuantity <= LowStockThreshold;

    public string AvailabilityLabel => Availability ? "On menu" : "Hidden";

    public string AvailabilityTone => Availability ? "available" : "muted";

    public string StockLabel => StockQuantity <= 0
        ? "Sold out"
        : StockQuantity <= LowStockThreshold
            ? $"{StockQuantity} left"
            : $"{StockQuantity} in stock";

    public string StockTone => StockQuantity <= 0
        ? "out"
        : StockQuantity <= LowStockThreshold
            ? "low"
            : "available";

    /// <summary>True once the dish appears on an order, which makes it undeletable.</summary>
    public bool HasOrderHistory => OrderedItemCount > 0;
}
