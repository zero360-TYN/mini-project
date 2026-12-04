namespace mini_project.Models;

/// <summary>
/// TRACKING_LOCATION — one GPS ping of a delivery, appended over time and read
/// newest-first to draw the driver's live position and route (docs/erd.png).
/// </summary>
public class TrackingLocation
{
    public int TrackingId { get; set; }

    public int DeliveryId { get; set; }

    public Delivery Delivery { get; set; } = null!;

    /// <summary>Decimal degrees, WGS 84 (the coordinate system Google Maps uses).</summary>
    public decimal Latitude { get; set; }

    public decimal Longitude { get; set; }

    public DateTime RecordedAt { get; set; }
}
