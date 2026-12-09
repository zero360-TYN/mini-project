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

    public async Task<int?> AssignDriverForOrderAsync(int orderId, int? userId, CancellationToken ct)
    {
        var order = await _db.Orders
            .AsNoTracking()
            .Where(o => o.OrderId == orderId
                && (userId == null || o.UserId == userId.Value))
            .FirstOrDefaultAsync(ct);

        if (order is null
            || !string.Equals(order.OrderStatus, OrderStatuses.ReadyForPickup, StringComparison.Ordinal))
        {
            return null;
        }

        // Assignment is idempotent: an order has at most one delivery.
        if (await _db.Deliveries.AsNoTracking().AnyAsync(d => d.OrderId == orderId, ct))
        {
            return null;
        }

        var driverId = await FindAvailableDriverIdAsync(ct);

        if (driverId is null)
        {
            _logger.LogInformation(
                "Order {OrderId} is ready for pickup but every driver is busy.",
                orderId);
            return null;
        }

        _db.Deliveries.Add(new Delivery
        {
            OrderId = orderId,
            DriverId = driverId.Value,
            DeliveryStatus = DeliveryStatuses.Assigned,
        });

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            // The unique index on DELIVERY.order_id protects against two
            // requests dispatching the same order at the same time.
            _logger.LogWarning(ex, "Could not assign a driver to order {OrderId}.", orderId);
            return null;
        }

        _logger.LogInformation(
            "Assigned driver {DriverId} to order {OrderId}.",
            driverId.Value,
            orderId);

        return driverId;
    }

    public async Task<int> AssignReadyForPickupOrdersAsync(int? userId, CancellationToken ct)
    {
        var query = _db.Orders
            .AsNoTracking()
            .Where(o => o.OrderStatus == OrderStatuses.ReadyForPickup
                && !_db.Deliveries.Any(d => d.OrderId == o.OrderId));

        if (userId is int customerId)
        {
            query = query.Where(o => o.UserId == customerId);
        }

        var orderIds = await query
            .Select(o => o.OrderId)
            .ToListAsync(ct);

        var assigned = 0;

        foreach (var orderId in orderIds)
        {
            if (await AssignDriverForOrderAsync(orderId, userId, ct) is not null)
            {
                assigned++;
            }
        }

        return assigned;
    }

    /// <summary>
    /// A driver is available when they have no delivery in an active status.
    /// Drivers are taken in id order, so dispatch rotates as each driver is
    /// occupied and released.
    /// </summary>
    private Task<int?> FindAvailableDriverIdAsync(CancellationToken ct) =>
        _db.Drivers
            .AsNoTracking()
            .Where(driver => !driver.Deliveries.Any(delivery =>
                DeliveryStatuses.ActiveStatuses.Contains(delivery.DeliveryStatus)))
            .OrderBy(driver => driver.DriverId)
            .Select(driver => (int?)driver.DriverId)
            .FirstOrDefaultAsync(ct);
}
