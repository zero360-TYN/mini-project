using Microsoft.EntityFrameworkCore;
using mini_project.Constants;

namespace mini_project.Services;

public sealed class DeliveryService : IDeliveryService
{
    private readonly DB _db;
    private readonly ILogger<DeliveryService> _logger;

    public DeliveryService(DB db, ILogger<DeliveryService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<DeliveryAssignmentResult> AssignDriverAsync(
        int orderId,
        int driverId,
        CancellationToken ct)
    {
        var order = await _db.Orders
            .Include(o => o.Delivery)
            .FirstOrDefaultAsync(o => o.OrderId == orderId, ct);

        if (order is null)
        {
            return DeliveryAssignmentResult.Failure($"Order #{orderId} was not found.");
        }

        if (!string.Equals(order.OrderStatus, OrderStatuses.ReadyForPickup, StringComparison.Ordinal))
        {
            return DeliveryAssignmentResult.Failure(
                $"Order #{orderId} is not ready for pickup yet, so a driver cannot be assigned.");
        }

        if (order.Delivery is not null)
        {
            return DeliveryAssignmentResult.Failure(
                $"Order #{orderId} already has a driver assigned.");
        }

        var driver = await _db.Drivers
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.DriverId == driverId, ct);

        if (driver is null)
        {
            return DeliveryAssignmentResult.Failure("Choose a valid driver.");
        }

        var isBusy = await _db.Deliveries
            .AsNoTracking()
            .AnyAsync(delivery =>
                delivery.DriverId == driverId
                && DeliveryStatuses.ActiveStatuses.Contains(delivery.DeliveryStatus), ct);

        if (isBusy)
        {
            return DeliveryAssignmentResult.Failure(
                $"{driver.DriverName} is already on another delivery. Choose an available driver.");
        }

        _db.Deliveries.Add(new Delivery
        {
            OrderId = orderId,
            DriverId = driverId,
            DeliveryStatus = DeliveryStatuses.Assigned,
        });

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            // The unique index on DELIVERY.order_id protects against two
            // requests assigning the same order at the same time.
            _logger.LogWarning(ex, "Could not assign driver {DriverId} to order {OrderId}.", driverId, orderId);
            return DeliveryAssignmentResult.Failure(
                $"Order #{orderId} could not be assigned. It may already have a driver.");
        }

        _logger.LogInformation(
            "Admin assigned driver {DriverId} to order {OrderId}.",
            driverId,
            orderId);

        return DeliveryAssignmentResult.Success(
            $"Driver {driver.DriverName} assigned to order #{orderId}.");
    }

    public async Task<DeliveryAssignmentResult> CompleteDeliveryAsync(
        int orderId,
        int? userId,
        CancellationToken ct)
    {
        var order = await _db.Orders
            .Include(o => o.Delivery)
            .ThenInclude(d => d!.Driver)
            .FirstOrDefaultAsync(o => o.OrderId == orderId
                && (userId == null || o.UserId == userId.Value), ct);

        if (order is null)
        {
            return DeliveryAssignmentResult.Failure($"Order #{orderId} was not found.");
        }

        if (order.Delivery is null)
        {
            return DeliveryAssignmentResult.Failure(
                $"No rider has been assigned to order #{orderId} yet.");
        }

        if (string.Equals(order.Delivery.DeliveryStatus, DeliveryStatuses.Cancelled, StringComparison.Ordinal))
        {
            return DeliveryAssignmentResult.Failure(
                $"The delivery for order #{orderId} was cancelled.");
        }

        if (string.Equals(order.Delivery.DeliveryStatus, DeliveryStatuses.Delivered, StringComparison.Ordinal)
            || string.Equals(order.OrderStatus, OrderStatuses.Delivered, StringComparison.Ordinal))
        {
            return DeliveryAssignmentResult.Success($"Order #{orderId} is already delivered.");
        }

        if (string.Equals(order.OrderStatus, OrderStatuses.Cancelled, StringComparison.Ordinal))
        {
            return DeliveryAssignmentResult.Failure(
                $"Order #{orderId} was cancelled and cannot be marked delivered.");
        }

        var now = DateTime.UtcNow;

        order.Delivery.DeliveryStatus = DeliveryStatuses.Delivered;
        order.Delivery.DeliveredTime = now;
        order.Delivery.PickupTime ??= now;
        order.OrderStatus = OrderStatuses.Delivered;

        await _db.SaveChangesAsync(ct);

        _logger.LogInformation(
            "Order {OrderId} was delivered by driver {DriverId}.",
            orderId,
            order.Delivery.DriverId);

        return DeliveryAssignmentResult.Success(
            $"Order #{orderId} was delivered. Driver {order.Delivery.Driver.DriverName} is now available.");
    }
}
