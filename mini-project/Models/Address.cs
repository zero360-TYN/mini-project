namespace mini_project.Models;

/// <summary>
/// ADDRESS — a delivery address saved by a user (docs/erd.png).
/// Multiple addresses per user; at most one may be flagged as default.
/// </summary>
public class Address
{
    public int AddressId { get; set; }

    /// <summary>
    /// Foreign key to USER.user_id. The column is created now, but no FK
    /// constraint exists until the User entity is added; when it is, add
    /// <c>public User User { get; set; } = null!;</c> here and configure
    /// <c>HasOne(a => a.User).WithMany(u => u.Addresses)</c> in DB.OnModelCreating.
    /// </summary>
    public int UserId { get; set; }

    public string RecipientName { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public string AddressLine { get; set; } = string.Empty;

    public string City { get; set; } = string.Empty;

    public string Postcode { get; set; } = string.Empty;

    public string State { get; set; } = string.Empty;

    /// <summary>Decimal degrees, WGS 84 (the coordinate system Google Maps uses).</summary>
    public decimal Latitude { get; set; }

    public decimal Longitude { get; set; }

    public bool IsDefault { get; set; }
}
