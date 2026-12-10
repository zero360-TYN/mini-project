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

    private static readonly TimeZoneInfo KualaLumpurTimeZone = ResolveKualaLumpurTimeZone();

    private readonly DB _db;
    private readonly ICheckoutService _checkout;

    public OrderController(DB db, ICheckoutService checkout)
    {
        _db = db;
        _checkout = checkout;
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

        var order = await _db.Orders
            .AsNoTracking()
            .Include(o => o.Address)
            .Include(o => o.Items)
            .ThenInclude(i => i.Product)
            .Include(o => o.Payments)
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
            CanCancel = OrderStatuses.IsCustomerCancellable(order.OrderStatus)
                && !order.Payments.Any(p => string.Equals(p.PaymentStatus, PaymentStatuses.Successful, StringComparison.Ordinal)),
        };

        return View(vm);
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
