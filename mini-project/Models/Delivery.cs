using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace mini_project.Models;

/// <summary>
/// DELIVERY — the delivery leg of one order: which driver handles it and how
/// far it has progressed (docs/erd.png).
/// </summary>
[Table("DELIVERY")]
public class Delivery
{
    // columns
    [Key, Column("delivery_id")]
    public int DeliveryId { get; set; }

    [Column("order_id")]
    public int OrderId { get; set; }

    [Column("driver_id")]
    public int DriverId { get; set; }

    /// <summary>
    /// Pending, Assigned, PickedUp, InTransit, Delivered, Cancelled.
    /// Promote to constants/enum when the status-transition logic lands.
    /// </summary>
    [Column("delivery_status"), MaxLength(30), Required]
    public string DeliveryStatus { get; set; } = string.Empty;

    /// <summary>UTC. Null until the driver collects the order.</summary>
    [Column("pickup_time")]
    public DateTime? PickupTime { get; set; }

    /// <summary>UTC. Null until the order reaches the customer.</summary>
    [Column("delivered_time")]
    public DateTime? DeliveredTime { get; set; }

    // navigational properties
    public Order Order { get; set; } = null!;

    // A driver keeps their history: never delete a driver out from under their deliveries.
    [DeleteBehavior(DeleteBehavior.Restrict)]
    public Driver Driver { get; set; } = null!;

    public List<TrackingLocation> TrackingLocations { get; set; } = [];
}
