using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace mini_project.Models;

/// <summary>
/// ORDER_ITEM — a purchased line of an order, with the price at order time so
/// later menu price changes do not rewrite history (docs/erd.png).
/// </summary>
[Table("ORDER_ITEM")]
public class OrderItem
{
    // columns
    [Key, Column("order_item_id")]
    public int OrderItemId { get; set; }

    [Column("order_id")]
    public int OrderId { get; set; }

    [Column("product_id")]
    public int ProductId { get; set; }

    [Column("quantity")]
    public int Quantity { get; set; }

    [Column("unit_price"), Precision(10, 2)]
    public decimal UnitPrice { get; set; }

    [Column("subtotal"), Precision(10, 2)]
    public decimal Subtotal { get; set; }

    // navigational properties
    public Order Order { get; set; } = null!;

    // Sales history keeps its product: never delete a product that was sold.
    [DeleteBehavior(DeleteBehavior.Restrict)]
    public Product Product { get; set; } = null!;
}
