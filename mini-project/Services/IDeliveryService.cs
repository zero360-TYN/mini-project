namespace mini_project.Services;

/// <summary>
/// Assigns available drivers to orders that are ready for pickup. Assignment is
/// idempotent, so callers may safely run it every time an order is viewed or
/// when the kitchen changes an order's status.
/// </summary>
public interface IDeliveryService
{
    /// <summary>
    /// Assigns a driver to one order when it is <c>ReadyForPickup</c> and has no
    /// delivery yet. Returns the assigned driver id, or null when the order is
    /// not eligible or every driver is busy. Pass <paramref name="userId"/> to
    /// restrict dispatch to one customer's order.
    /// </summary>
    Task<int?> AssignDriverForOrderAsync(int orderId, int? userId, CancellationToken ct);

    /// <summary>
    /// Assigns drivers to all ready-for-pickup orders without a delivery,
    /// optionally limited to one customer. Returns the number of new deliveries.
    /// </summary>
    Task<int> AssignReadyForPickupOrdersAsync(int? userId, CancellationToken ct);
}
