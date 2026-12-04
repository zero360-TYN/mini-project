namespace mini_project.Models;

/// <summary>
/// DELIVERY — the delivery leg of one order: which driver handles it and how
/// far it has progressed (docs/erd.png).
/// </summary>
public class Delivery
{
    public int DeliveryId { get; set; }

    /// <summary>
    /// Foreign key to ORDERS.order_id. The column is created now, but no FK
    /// constraint exists until the Order entity is added; when it is, add
    /// <c>public Order Order { get; set; } = null!;</c> here and configure
    /// <c>HasOne(d => d.Order).WithOne(o => o.Delivery)</c> in DB.OnModelCreating.
    /// </summary>
    public int OrderId { get; set; }

    public int DriverId { get; set; }

    public Driver Driver { get; set; } = null!;

    /// <summary>
    /// Current state, as a string per the ERD and the shared order-status style:
    /// Pending, Assigned, PickedUp, InTransit, Delivered, Cancelled.
    /// Promote to constants/enum when the status-transition logic lands.
    /// </summary>
    public string DeliveryStatus { get; set; } = string.Empty;

    /// <summary>When the driver collected the order. Null until then.</summary>
    public DateTime? PickupTime { get; set; }

    /// <summary>When the order reached the customer. Null until then.</summary>
    public DateTime? DeliveredTime { get; set; }

    public ICollection<TrackingLocation> TrackingLocations { get; set; } = new List<TrackingLocation>();
}
