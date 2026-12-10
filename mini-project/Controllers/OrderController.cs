using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using mini_project.Constants;
using mini_project.Extensions;
using mini_project.Services;

namespace mini_project.Controllers;

/// <summary>
/// Turns the signed-in customer's cart into an order, and shows their order
/// history. Every query is scoped to the current user, and every amount is
/// recalculated here — prices and totals from the browser are never trusted.
/// </summary>
[Authorize]
public class OrderController : Controller
{
    private const int HistoryPageSize = 10;
    private const int DashboardPageSize = 8;

    private static readonly TimeZoneInfo KualaLumpurTimeZone = ResolveKualaLumpurTimeZone();

    private readonly DB _db;
    private readonly ICheckoutService _checkout;
    private readonly IConfiguration _configuration;

    public OrderController(
        DB db,
        ICheckoutService checkout,
        IConfiguration configuration)
    {
        _db = db;
        _checkout = checkout;
        _configuration = configuration;
    }

    // ==============
    // Checkout
    // ==============
    [HttpGet]
    public async Task<IActionResult> Checkout(CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var vm = await _checkout.BuildAsync(userId.Value, ct, DeliveryAddressCookie.Read(Request));

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(CheckoutVM vm, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            return View(await BuildSubmittedCheckoutVMAsync(userId.Value, vm, ct));
        }

        var result = await _checkout.PlaceOrderAsync(
            userId.Value,
            vm.AddressId,
            vm.PaymentMethod,
            ct);

        if (!result.Succeeded)
        {
            AddCheckoutErrors(result);
            return View(await BuildSubmittedCheckoutVMAsync(userId.Value, vm, ct));
        }

        var orderId = result.OrderId!.Value;

        if (string.Equals(vm.PaymentMethod, PaymentMethods.Card, StringComparison.Ordinal))
        {
            // Card orders are paid from the order detail page, which starts a Stripe
            // Checkout Session. Cash orders simply wait for an admin to confirm them.
            TempData["Success"] = $"Order #{orderId} placed. Complete the card payment to confirm it.";
            return RedirectToAction(nameof(Details), new { id = orderId });
        }

        TempData["Success"] = $"Order #{orderId} confirmed. Pay cash when your food arrives.";

        return RedirectToAction(nameof(Details), new { id = orderId });
    }

    // ==============
    // Delivery dashboard (active orders + delivered/cancelled filters)
    // ==============
    [HttpGet]
    public async Task<IActionResult> Index(
        string filter = OrderFilters.Active,
        int page = 1,
        CancellationToken ct = default)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Challenge();
        }

        // Delivery dispatch is manual: an admin assigns a driver from the admin
        // order page, so the customer view only reads the delivery state.

        var ordersQuery = _db.Orders
            .AsNoTracking()
            .Where(o => o.UserId == userId.Value);

        var selectedFilter = OrderFilters.Normalize(filter);
        var statuses = OrderFilters.StatusesFor(selectedFilter);

        var filteredQuery = string.Equals(selectedFilter, OrderFilters.All, StringComparison.Ordinal)
            ? ordersQuery
            : ordersQuery.Where(o => statuses.Contains(o.OrderStatus));

        var totalCount = await filteredQuery.CountAsync(ct);
        var totalPages = (int)Math.Ceiling(totalCount / (double)DashboardPageSize);
        var currentPage = Math.Clamp(page, 1, Math.Max(1, totalPages));

        var orders = await filteredQuery
            .OrderByDescending(o => o.OrderDate)
            .ThenByDescending(o => o.OrderId)
            .Skip((currentPage - 1) * DashboardPageSize)
            .Take(DashboardPageSize)
            .Select(o => new OrderOverviewItemVM
            {
                OrderId = o.OrderId,
                OrderDate = o.OrderDate,
                OrderStatus = o.OrderStatus,
                ItemCount = o.Items.Sum(i => i.Quantity),
                TotalAmount = o.TotalAmount,
                DeliveryStatus = o.Delivery != null ? o.Delivery.DeliveryStatus : null,
                DriverName = o.Delivery != null ? o.Delivery.Driver.DriverName : null,
                DriverPhone = o.Delivery != null ? o.Delivery.Driver.Phone : null,
                VehicleNumber = o.Delivery != null ? o.Delivery.Driver.VehicleNumber : null,
                PickupTime = o.Delivery != null ? o.Delivery.PickupTime : null,
            })
            .ToListAsync(ct);

        foreach (var order in orders)
        {
            order.OrderDate = ToKualaLumpur(order.OrderDate);

            if (order.PickupTime is not null)
            {
                order.PickupTime = ToKualaLumpur(order.PickupTime.Value);
            }
        }

        var statusCounts = await ordersQuery
            .GroupBy(o => o.OrderStatus)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToListAsync(ct);

        int CountForFilter(string value)
        {
            if (string.Equals(value, OrderFilters.All, StringComparison.Ordinal))
            {
                return statusCounts.Sum(row => row.Count);
            }

            var wanted = OrderFilters.StatusesFor(value);

            return statusCounts
                .Where(row => wanted.Contains(row.Status, StringComparer.Ordinal))
                .Sum(row => row.Count);
        }

        var filters = OrderFilters.Values
            .Select(value => new OrderFilterOptionVM
            {
                Value = value,
                Label = OrderFilters.GetLabel(value),
                Count = CountForFilter(value),
                IsSelected = string.Equals(value, selectedFilter, StringComparison.Ordinal),
            })
            .ToList();

        var vm = new OrderOverviewVM
        {
            Orders = orders,
            Filters = filters,
            Filter = selectedFilter,
            Page = currentPage,
            PageSize = DashboardPageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
        };

        return View(vm);
    }

    // ==============
    // Order history
    // ==============
    [HttpGet]
    public async Task<IActionResult> History(int page = 1, CancellationToken ct = default)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var ordersQuery = _db.Orders
            .AsNoTracking()
            .Where(o => o.UserId == userId);

        var totalCount = await ordersQuery.CountAsync(ct);
        var totalPages = (int)Math.Ceiling(totalCount / (double)HistoryPageSize);
        var currentPage = Math.Clamp(page, 1, Math.Max(1, totalPages));

        var orders = await ordersQuery
            .OrderByDescending(o => o.OrderDate)
            .ThenByDescending(o => o.OrderId)
            .Skip((currentPage - 1) * HistoryPageSize)
            .Take(HistoryPageSize)
            .Select(o => new OrderHistoryItemVM
            {
                OrderId = o.OrderId,
                OrderDate = o.OrderDate,
                OrderStatus = o.OrderStatus,
                ItemCount = o.Items.Sum(i => i.Quantity),
                TotalAmount = o.TotalAmount,
            })
            .ToListAsync(ct);

        foreach (var order in orders)
        {
            order.OrderDate = ToKualaLumpur(order.OrderDate);
        }

        var vm = new OrderHistoryVM
        {
            Orders = orders,
            Page = currentPage,
            PageSize = HistoryPageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
        };

        return View(vm);
    }

    // ==============
    // Order detail
    // ==============
    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Challenge();
        }

        // Delivery dispatch is manual: an admin assigns a rider separately. The
        // detail page therefore only reads the current delivery state.
        var order = await _db.Orders
            .AsNoTracking()
            .Include(o => o.Address)
            .Include(o => o.Items)
            .ThenInclude(i => i.Product)
            .Include(o => o.Payments)
            .Include(o => o.Delivery)
            .ThenInclude(d => d!.Driver)
            .AsSplitQuery()
            .FirstOrDefaultAsync(o => o.OrderId == id && o.UserId == userId, ct);

        if (order is null)
        {
            return NotFound();
        }

        var payment = order.Payments
            .OrderByDescending(p => p.PaymentId)
            .FirstOrDefault();

        var vm = new OrderDetailVM
        {
            OrderId = order.OrderId,
            OrderDate = ToKualaLumpur(order.OrderDate),
            OrderStatus = order.OrderStatus,
            TotalAmount = order.TotalAmount,
            RecipientName = order.Address.RecipientName,
            Phone = order.Address.Phone,
            AddressLine = order.Address.AddressLine,
            City = order.Address.City,
            Postcode = order.Address.Postcode,
            State = order.Address.State,
            Items = order.Items
                .OrderBy(i => i.OrderItemId)
                .Select(i => new OrderLineVM
                {
                    ProductName = i.Product.ProductName,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice,
                    Subtotal = i.Subtotal,
                })
                .ToList(),
            PaymentMethod = payment?.PaymentMethod,
            PaymentStatus = payment?.PaymentStatus,
            PaymentDate = payment?.PaymentDate is null ? null : ToKualaLumpur(payment.PaymentDate.Value),
            TransactionId = payment?.TransactionId,
            DeliveryStatus = order.Delivery?.DeliveryStatus,
            DriverName = order.Delivery?.Driver.DriverName,
            DriverPhone = order.Delivery?.Driver.Phone,
            VehicleNumber = order.Delivery?.Driver.VehicleNumber,
            PickupTime = order.Delivery?.PickupTime is null
                ? null
                : ToKualaLumpur(order.Delivery.PickupTime.Value),
            CanCancel = OrderStatuses.IsCustomerCancellable(order.OrderStatus)
                && !order.Payments.Any(p => string.Equals(p.PaymentStatus, PaymentStatuses.Successful, StringComparison.Ordinal)),
        };

        return View(vm);
    }

    // ==============
    // Rider tracking map
    // ==============
    [HttpGet]
    public async Task<IActionResult> Track(int id, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var order = await _db.Orders
            .AsNoTracking()
            .Include(o => o.Address)
            .Include(o => o.Delivery)
            .ThenInclude(d => d!.Driver)
            .Include(o => o.Delivery)
            .ThenInclude(d => d!.TrackingLocations)
            .AsSplitQuery()
            .FirstOrDefaultAsync(o => o.OrderId == id && o.UserId == userId, ct);

        if (order is null)
        {
            return NotFound();
        }

        SetMapApiKey();

        var vm = new DeliveryTrackingVM
        {
            OrderId = order.OrderId,
            OrderStatus = order.OrderStatus,
            DeliveryStatus = order.Delivery?.DeliveryStatus,
            DriverName = order.Delivery?.Driver.DriverName,
            DriverPhone = order.Delivery?.Driver.Phone,
            VehicleNumber = order.Delivery?.Driver.VehicleNumber,
            RecipientName = order.Address.RecipientName,
            Phone = order.Address.Phone,
            AddressLine = order.Address.AddressLine,
            City = order.Address.City,
            Postcode = order.Address.Postcode,
            State = order.Address.State,
            DestinationLatitude = order.Address.Latitude,
            DestinationLongitude = order.Address.Longitude,
            RoutePoints = order.Delivery?.TrackingLocations
                .OrderBy(point => point.RecordedAt)
                .Select(point => new DeliveryTrackingPointVM
                {
                    Latitude = point.Latitude,
                    Longitude = point.Longitude,
                })
                .ToList() ?? [],
        };

        return View(vm);
    }

    /// <summary>
    /// Lightweight state check used by the tracking page so it reloads when an
    /// admin assigns a driver or the delivery status changes elsewhere.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> TrackingState(int id, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var state = await _db.Orders
            .AsNoTracking()
            .Where(o => o.OrderId == id && o.UserId == userId)
            .Select(o => new
            {
                orderStatus = o.OrderStatus,
                deliveryStatus = o.Delivery != null ? o.Delivery.DeliveryStatus : null,
                driverName = o.Delivery != null ? o.Delivery.Driver.DriverName : null,
            })
            .FirstOrDefaultAsync(ct);

        return state is null ? NotFound() : Json(state);
    }

    // ==============
    // Cancel a pending order
    // ==============
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var order = await _db.Orders
            .Include(o => o.Items)
            .Include(o => o.Payments)
            .FirstOrDefaultAsync(o => o.OrderId == id && o.UserId == userId, ct);

        if (order is null)
        {
            return NotFound();
        }

        if (!OrderStatuses.IsCustomerCancellable(order.OrderStatus))
        {
            TempData["Error"] = "This order can no longer be cancelled because it is already being prepared or delivered.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // A paid card order must be refunded through Stripe instead of being
        // cancelled from the website.
        if (order.Payments.Any(p => string.Equals(p.PaymentStatus, PaymentStatuses.Successful, StringComparison.Ordinal)))
        {
            TempData["Error"] = "This order has already been paid by card, so it cannot be cancelled online.";
            return RedirectToAction(nameof(Details), new { id });
        }

        order.OrderStatus = OrderStatuses.Cancelled;

        foreach (var payment in order.Payments.Where(p => p.PaymentStatus == PaymentStatuses.Pending))
        {
            payment.PaymentStatus = PaymentStatuses.Cancelled;
        }

        var productIds = order.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = await _db.Products
            .Where(p => productIds.Contains(p.ProductId))
            .ToDictionaryAsync(p => p.ProductId, ct);

        foreach (var item in order.Items)
        {
            if (products.TryGetValue(item.ProductId, out var product))
            {
                product.StockQuantity += item.Quantity;
            }
        }

        await _db.SaveChangesAsync(ct);

        TempData["Success"] = $"Order #{order.OrderId} was cancelled.";

        return RedirectToAction(nameof(Details), new { id });
    }

    // ==============
    // Helpers
    // ==============
    private async Task<CheckoutVM> BuildSubmittedCheckoutVMAsync(
        int userId,
        CheckoutVM submitted,
        CancellationToken ct)
    {
        var vm = await _checkout.BuildAsync(userId, ct, DeliveryAddressCookie.Read(Request));

        vm.AddressId = submitted.AddressId;

        if (PaymentMethods.IsSupported(submitted.PaymentMethod))
        {
            vm.PaymentMethod = submitted.PaymentMethod;
        }

        return vm;
    }

    private void AddCheckoutErrors(OrderCheckoutResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(error.Field, error.Message);
        }
    }

    private void SetMapApiKey()
    {
        ViewData["GoogleMapsApiKey"] = _configuration["Google:ApiKey"];
    }

    private static DateTime ToKualaLumpur(DateTime value)
    {
        if (value.Kind == DateTimeKind.Local)
        {
            value = value.ToUniversalTime();
        }
        else if (value.Kind == DateTimeKind.Unspecified)
        {
            value = DateTime.SpecifyKind(value, DateTimeKind.Utc);
        }

        return TimeZoneInfo.ConvertTimeFromUtc(value, KualaLumpurTimeZone);
    }

    private static TimeZoneInfo ResolveKualaLumpurTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Asia/Kuala_Lumpur");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.Utc;
        }
        catch (InvalidTimeZoneException)
        {
            return TimeZoneInfo.Utc;
        }
    }
}
