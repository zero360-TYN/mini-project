using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace mini_project.Models;

/// <summary>
/// PAYMENT — one payment attempt for an order (docs/erd.png). Status follows the
/// ERD: Pending, Successful, Cancelled.
/// </summary>
[Table("PAYMENT")]
public class Payment
{
    // columns
    [Key, Column("payment_id")]
    public int PaymentId { get; set; }

    [Column("order_id")]
    public int OrderId { get; set; }

    [Column("payment_method"), MaxLength(50), Required]
    public string PaymentMethod { get; set; } = string.Empty;

    [Column("amount"), Precision(10, 2)]
    public decimal Amount { get; set; }

    [Column("payment_status"), MaxLength(20), Required]
    public string PaymentStatus { get; set; } = "Pending";

    /// <summary>UTC. Null while the payment is still pending.</summary>
    [Column("payment_date")]
    public DateTime? PaymentDate { get; set; }

    /// <summary>Gateway reference; null until the gateway responds.</summary>
    [Column("transaction_id"), MaxLength(100)]
    public string? TransactionId { get; set; }

    // navigational properties
    // Financial records are kept: an order with a payment cannot be deleted.
    [DeleteBehavior(DeleteBehavior.Restrict)]
    public Order Order { get; set; } = null!;
}
