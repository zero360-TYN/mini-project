using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace mini_project.Models;

/// <summary>
/// ADDRESS — a delivery address saved by a user (docs/erd.png).
/// </summary>
[Table("ADDRESS")]
public class Address
{
    // columns
    [Key, Column("address_id")]
    public int AddressId { get; set; }

    [Column("user_id")]
    public int UserId { get; set; }

    [Column("recipient_name"), MaxLength(100), Required]
    public string RecipientName { get; set; } = string.Empty;

    [Column("phone"), MaxLength(20), Required]
    public string Phone { get; set; } = string.Empty;

    [Column("address_line"), MaxLength(255), Required]
    public string AddressLine { get; set; } = string.Empty;

    [Column("city"), MaxLength(100), Required]
    public string City { get; set; } = string.Empty;

    [Column("postcode"), MaxLength(10), Required]
    public string Postcode { get; set; } = string.Empty;

    [Column("state"), MaxLength(50), Required]
    public string State { get; set; } = string.Empty;

    /// <summary>Decimal degrees, WGS 84 (the coordinate system Google Maps uses).</summary>
    [Column("latitude"), Precision(9, 6)]
    public decimal Latitude { get; set; }

    [Column("longitude"), Precision(9, 6)]
    public decimal Longitude { get; set; }

    [Column("is_default")]
    public bool IsDefault { get; set; }

    // navigational properties
    public AppUser User { get; set; } = null!;
}
