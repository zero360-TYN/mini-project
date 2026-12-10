namespace mini_project.Services;

/// <summary>
/// Places a delivery for an order when an admin assigns a driver. Dispatch is
/// manual: the customer pages only read the delivery state.
/// </summary>
public interface IDeliveryService
{
    /// <summary>
    /// Assigns the chosen driver to a <c>ReadyForPickup</c> order that has no
    /// delivery yet. Fails with a user-facing message when the order or driver
    /// is not eligible, or when the driver is already on another delivery.
    /// </summary>
    Task<DeliveryAssignmentResult> AssignDriverAsync(
        int orderId,
        int driverId,
        CancellationToken ct);

    /// <summary>
    /// Marks the order and its delivery as delivered. The driver becomes
    /// available automatically because availability is derived from active
    /// delivery statuses. Passing <paramref name="userId"/> restricts the update
    /// to one customer's order.
    /// </summary>
    Task<DeliveryAssignmentResult> CompleteDeliveryAsync(
        int orderId,
        int? userId,
        CancellationToken ct);
}
