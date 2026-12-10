using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace mini_project.Models;

/// <summary>CART — the open shopping cart of one user (docs/erd.png).</summary>
[Table("CART")]
public class Cart
{
    // columns
    [Key, Column("cart_id")]
    public int CartId { get; set; }

    [Column("user_id")]
    public int UserId { get; set; }

    /// <summary>UTC.</summary>
    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>UTC. Bumped on every cart change.</summary>
    [Column("updated_at")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // navigational properties
    public AppUser User { get; set; } = null!;
    public List<CartItem> Items { get; set; } = [];
}
