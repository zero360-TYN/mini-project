using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace mini_project.Models;

/// <summary>
/// PRODUCT — a sellable menu item with its price and stock level (docs/erd.png).
/// </summary>
[Table("PRODUCT")]
public class Product
{
    // columns
    [Key, Column("product_id")]
    public int ProductId { get; set; }

    [Column("category_id")]
    public int CategoryId { get; set; }

    [Column("product_name"), MaxLength(100), Required]
    public string ProductName { get; set; } = string.Empty;

    [Column("description"), MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    [Column("price"), Precision(10, 2)]
    public decimal Price { get; set; }

    [Column("stock_quantity")]
    public int StockQuantity { get; set; }

    [Column("low_stock_threshold")]
    public int LowStockThreshold { get; set; }

    /// <summary>File name under wwwroot/images, not a URL.</summary>
    [Column("product_image"), MaxLength(255)]
    public string ProductImage { get; set; } = string.Empty;

    [Column("availability")]
    public bool Availability { get; set; }

    // navigational properties
    public Category Category { get; set; } = null!;
    public List<CartItem> CartItems { get; set; } = [];
    public List<OrderItem> OrderItems { get; set; } = [];
    public List<Review> Reviews { get; set; } = [];
}
