using mini_project.Constants;

namespace mini_project.ViewModels;

/// <summary>
/// Data for the customer's rider-tracking map: the kitchen, the delivery
/// address, the assigned rider, and any recorded route points.
/// </summary>
public class DeliveryTrackingVM
{
    public int OrderId { get; set; }

    public string OrderStatus { get; set; } = string.Empty;

    /// <summary>Null until an admin assigns a driver.</summary>
    public string? DeliveryStatus { get; set; }

    public string? DriverName { get; set; }

    public string? DriverPhone { get; set; }

    public string? VehicleNumber { get; set; }

    public string RecipientName { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public string AddressLine { get; set; } = string.Empty;

    public string City { get; set; } = string.Empty;

    public string Postcode { get; set; } = string.Empty;

    public string State { get; set; } = string.Empty;

    public decimal RestaurantLatitude { get; set; } = RestaurantLocation.Latitude;

    public decimal RestaurantLongitude { get; set; } = RestaurantLocation.Longitude;

    public decimal DestinationLatitude { get; set; }

    public decimal DestinationLongitude { get; set; }

    /// <summary>Recorded route points, oldest first. May be empty for new deliveries.</summary>
    public IReadOnlyList<DeliveryTrackingPointVM> RoutePoints { get; set; } = [];

    public bool HasDestinationCoordinates =>
        DestinationLatitude != 0m && DestinationLongitude != 0m;

    public bool HasDelivery => DeliveryStatus is not null;

    public bool IsDelivered =>
        string.Equals(OrderStatus, OrderStatuses.Delivered, StringComparison.Ordinal)
        || string.Equals(DeliveryStatus, DeliveryStatuses.Delivered, StringComparison.Ordinal);

    public bool IsCancelled =>
        string.Equals(OrderStatus, OrderStatuses.Cancelled, StringComparison.Ordinal)
        || string.Equals(DeliveryStatus, DeliveryStatuses.Cancelled, StringComparison.Ordinal);

    /// <summary>The animation should run only for an assigned, unfinished delivery.</summary>
    public bool CanAnimate => HasDelivery && !IsDelivered && !IsCancelled;

    public bool IsAwaitingDriver =>
        string.Equals(OrderStatus, OrderStatuses.ReadyForPickup, StringComparison.Ordinal)
        && !HasDelivery;

    public string StatusLabel => OrderStatuses.GetLabel(OrderStatus);

    public string? DeliveryStatusLabel =>
        DeliveryStatus is null ? null : DeliveryStatuses.GetLabel(DeliveryStatus);
}
