using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace mini_project.Models;

/// <summary>
/// TRACKING_LOCATION — one GPS ping of a delivery, appended over time and read
/// newest-first to draw the driver's live position and route (docs/erd.png).
/// </summary>
[Table("TRACKING_LOCATION")]
public class TrackingLocation
{
    // columns
    [Key, Column("tracking_id")]
    public int TrackingId { get; set; }

    [Column("delivery_id")]
    public int DeliveryId { get; set; }

    /// <summary>Decimal degrees, WGS 84 (the coordinate system Google Maps uses).</summary>
    [Column("latitude"), Precision(9, 6)]
    public decimal Latitude { get; set; }

    [Column("longitude"), Precision(9, 6)]
    public decimal Longitude { get; set; }

    [Column("recorded_at")]
    public DateTime RecordedAt { get; set; }

    // navigational properties
    public Delivery Delivery { get; set; } = null!;
}
