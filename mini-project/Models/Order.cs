using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace mini_project.Models;

/// <summary>
/// ORDERS — one placed order: who ordered it, which saved address it ships to,
/// and its order-level status (docs/erd.png). The delivery leg is in DELIVERY.
/// </summary>
[Table("ORDERS")]
public class Order
{
    // columns
    [Key, Column("order_id")]
    public int OrderId { get; set; }

    [Column("user_id")]
    public int UserId { get; set; }

    [Column("address_id")]
    public int AddressId { get; set; }

    /// <summary>UTC. Convert to Asia/Kuala_Lumpur for display.</summary>
    [Column("order_date")]
    public DateTime OrderDate { get; set; } = DateTime.UtcNow;

    /// <summary>Sum of the order items at order time; recalculated server-side, never trusted from the client.</summary>
    [Column("total_amount"), Precision(10, 2)]
    public decimal TotalAmount { get; set; }

    /// <summary>Pending, Confirmed, Preparing, ReadyForPickup, OutForDelivery, Delivered, Cancelled.</summary>
    [Column("order_status"), MaxLength(30), Required]
    public string OrderStatus { get; set; } = string.Empty;

    // navigational properties
    // Order history is kept: deleting the user or the address must not take orders with it.
    [DeleteBehavior(DeleteBehavior.Restrict)]
    public AppUser User { get; set; } = null!;

    [DeleteBehavior(DeleteBehavior.Restrict)]
    public Address Address { get; set; } = null!;

    public List<OrderItem> Items { get; set; } = [];
    public List<Payment> Payments { get; set; } = [];
    public List<Review> Reviews { get; set; } = [];

    /// <summary>Null until a delivery is created for this order.</summary>
    public Delivery? Delivery { get; set; }
}
