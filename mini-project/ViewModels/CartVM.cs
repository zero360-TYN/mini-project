namespace mini_project.ViewModels;

/// <summary>The shopping cart page: its lines, item count and money total.</summary>
public class CartVM
{
    public IReadOnlyList<CartItemVM> Items { get; set; } = [];

    public int ItemCount { get; set; }

    public decimal TotalAmount { get; set; }

    public bool IsEmpty => Items.Count == 0;

    public bool HasStockWarning => Items.Any(item => !item.IsAvailable || item.Quantity > item.StockQuantity);
}
