using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace mini_project.Models;

/// <summary>
/// REVIEW — a rating and comment left by a user for a product they bought in an
/// order (docs/erd.png).
/// </summary>
[Table("REVIEW")]
public class Review
{
    // columns
    [Key, Column("review_id")]
    public int ReviewId { get; set; }

    [Column("user_id")]
    public int UserId { get; set; }

    [Column("product_id")]
    public int ProductId { get; set; }

    [Column("order_id")]
    public int OrderId { get; set; }

    [Column("rating"), Range(1, 5)]
    public int Rating { get; set; }

    [Column("comment"), MaxLength(1000)]
    public string Comment { get; set; } = string.Empty;

    /// <summary>UTC.</summary>
    [Column("review_date")]
    public DateTime ReviewDate { get; set; } = DateTime.UtcNow;

    // navigational properties
    public AppUser User { get; set; } = null!;
    public Product Product { get; set; } = null!;
    public Order Order { get; set; } = null!;
}
