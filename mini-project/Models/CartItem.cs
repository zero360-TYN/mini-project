using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace mini_project.Models;

/// <summary>CART_ITEM — one product line inside a cart (docs/erd.png).</summary>
[Table("CART_ITEM")]
public class CartItem
{
    // columns
    [Key, Column("cart_item_id")]
    public int CartItemId { get; set; }

    [Column("cart_id")]
    public int CartId { get; set; }

    [Column("product_id")]
    public int ProductId { get; set; }

    [Column("quantity")]
    public int Quantity { get; set; }

    [Column("subtotal"), Precision(10, 2)]
    public decimal Subtotal { get; set; }

    // navigational properties
    public Cart Cart { get; set; } = null!;
    public Product Product { get; set; } = null!;
}
