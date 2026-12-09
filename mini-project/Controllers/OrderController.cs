using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using mini_project.Constants;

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

    private static readonly IReadOnlyList<PaymentMethodOptionVM> PaymentOptions =
        PaymentMethods.All
            .Select(method => new PaymentMethodOptionVM
            {
                Value = method,
                Label = PaymentMethods.GetLabel(method),
                Description = PaymentMethods.GetDescription(method),
            })
            .ToList();

    private readonly DB _db;

    public OrderController(DB db)
    {
        _db = db;
    }

    // ==============
    // Checkout
    // ==============
    [HttpGet]
    public async Task<IActionResult> Checkout(CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var cart = await _db.Carts
            .AsNoTracking()
            .Include(c => c.Items)
            .ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(c => c.UserId == userId, ct);

        var vm = await BuildCheckoutVMAsync(userId.Value, cart, ct);

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(CheckoutVM vm, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var cart = await _db.Carts
            .Include(c => c.Items)
            .ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(c => c.UserId == userId, ct);

        ValidateCart(cart, ModelState);

        if (!string.IsNullOrWhiteSpace(vm.PaymentMethod) && !PaymentMethods.IsSupported(vm.PaymentMethod))
        {
            ModelState.AddModelError(nameof(vm.PaymentMethod), "Choose a supported payment method.");
        }

        // Only addresses that belong to this user may be used, even if a crafted
        // form posts someone else's address id.
        var addressIsOwned = vm.AddressId > 0
            && await _db.Addresses
                .AsNoTracking()
                .AnyAsync(a => a.AddressId == vm.AddressId && a.UserId == userId, ct);

        if (vm.AddressId > 0 && !addressIsOwned)
        {
            ModelState.AddModelError(nameof(vm.AddressId), "Choose one of your saved delivery addresses.");
        }

        if (!ModelState.IsValid)
        {
            var invalidVm = await BuildCheckoutVMAsync(userId.Value, cart, ct);
            invalidVm.AddressId = vm.AddressId;
            invalidVm.PaymentMethod = vm.PaymentMethod;
            return View(invalidVm);
        }

        // ValidateCart guarantees a non-empty cart before we reach this point.
        var checkoutCart = cart!;
        var total = checkoutCart.Items.Sum(item => item.Product.Price * item.Quantity);

        var order = new Order
        {
            UserId = userId.Value,
            AddressId = vm.AddressId,
            OrderDate = DateTime.UtcNow,
            OrderStatus = OrderStatuses.Pending,
            TotalAmount = total,
            Items = checkoutCart.Items.Select(item => new OrderItem
            {
                ProductId = item.ProductId,
                Quantity = item.Quantity,
                UnitPrice = item.Product.Price,
                Subtotal = item.Product.Price * item.Quantity,
            }).ToList(),
        };

        // The order is payable straight away; the payment module confirms it later.
        order.Payments.Add(new Payment
        {
            PaymentMethod = vm.PaymentMethod,
            Amount = total,
            PaymentStatus = PaymentStatuses.Pending,
        });

        foreach (var item in checkoutCart.Items)
        {
            item.Product.StockQuantity -= item.Quantity;
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);

        _db.Orders.Add(order);
        // Checking out consumes the cart: deleting it also removes its CART_ITEM rows.
        _db.Carts.Remove(checkoutCart);

        await _db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        TempData["Success"] = $"Order #{order.OrderId} placed. Your payment is pending.";

        return RedirectToAction(nameof(Details), new { id = order.OrderId });
    }

    // ==============
    // Order history
    // ==============
    [HttpGet]
    public async Task<IActionResult> History(int page = 1, CancellationToken ct = default)
    {
        var userId = GetCurrentUserId();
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
        var userId = GetCurrentUserId();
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
            CanCancel = order.OrderStatus == OrderStatuses.Pending,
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
        var userId = GetCurrentUserId();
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

        if (order.OrderStatus != OrderStatuses.Pending)
        {
            TempData["Error"] = "Only pending orders can be cancelled.";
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
    private async Task<CheckoutVM> BuildCheckoutVMAsync(int userId, Cart? cart, CancellationToken ct)
    {
        var addresses = await _db.Addresses
            .AsNoTracking()
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.IsDefault)
            .ThenBy(a => a.AddressId)
            .Select(a => new AddressOptionVM
            {
                AddressId = a.AddressId,
                RecipientName = a.RecipientName,
                Phone = a.Phone,
                AddressLine = a.AddressLine,
                City = a.City,
                Postcode = a.Postcode,
                State = a.State,
                IsDefault = a.IsDefault,
            })
            .ToListAsync(ct);

        var items = cart?.Items
            .OrderBy(i => i.CartItemId)
            .Select(i => new CheckoutItemVM
            {
                ProductId = i.ProductId,
                ProductName = i.Product.ProductName,
                Quantity = i.Quantity,
                UnitPrice = i.Product.Price,
                Subtotal = i.Product.Price * i.Quantity,
            })
            .ToList() ?? [];

        var defaultAddress = addresses.FirstOrDefault(a => a.IsDefault) ?? addresses.FirstOrDefault();

        return new CheckoutVM
        {
            Items = items,
            Addresses = addresses,
            PaymentMethods = PaymentOptions,
            TotalAmount = items.Sum(i => i.Subtotal),
            AddressId = defaultAddress?.AddressId ?? 0,
            PaymentMethod = PaymentOptions[0].Value,
        };
    }

    private static void ValidateCart(Cart? cart, ModelStateDictionary modelState)
    {
        if (cart is null || cart.Items.Count == 0)
        {
            modelState.AddModelError(string.Empty, "Your cart is empty, so there is nothing to check out.");
            return;
        }

        foreach (var item in cart.Items)
        {
            if (item.Quantity <= 0)
            {
                modelState.AddModelError(string.Empty, $"{item.Product.ProductName} has an invalid quantity in your cart.");
            }
            else if (!item.Product.Availability)
            {
                modelState.AddModelError(string.Empty, $"{item.Product.ProductName} is not available right now.");
            }
            else if (item.Quantity > item.Product.StockQuantity)
            {
                modelState.AddModelError(string.Empty, $"Only {item.Product.StockQuantity} \u00d7 {item.Product.ProductName} left in stock.");
            }
        }
    }

    private int? GetCurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(value, out var userId) ? userId : null;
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
