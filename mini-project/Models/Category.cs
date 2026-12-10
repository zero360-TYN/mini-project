using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace mini_project.Models;

/// <summary>CATEGORY — a menu grouping such as rice, noodles or drinks (docs/erd.png).</summary>
[Table("CATEGORY")]
public class Category
{
    // columns
    [Key, Column("category_id")]
    public int CategoryId { get; set; }

    [Column("category_name"), MaxLength(100), Required]
    public string CategoryName { get; set; } = string.Empty;

    [Column("description"), MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    // navigational properties
    public List<Product> Products { get; set; } = [];
}
