using Microsoft.EntityFrameworkCore;
using mini_project.Constants;

namespace mini_project.Services;

public sealed class CheckoutService : ICheckoutService
{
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

    public CheckoutService(DB db)
    {
        _db = db;
    }

    public async Task<CheckoutVM> BuildAsync(int userId, CancellationToken ct, int? preferredAddressId = null)
    {
        var cart = await _db.Carts
            .AsNoTracking()
            .Include(c => c.Items)
            .ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(c => c.UserId == userId, ct);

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

        // The navigation location picker remembers its choice in a cookie. Fall
        // back to the marked default when that address was deleted or belongs
        // to another user.
        var preferredAddress = preferredAddressId is int preferredId
            ? addresses.FirstOrDefault(a => a.AddressId == preferredId)
            : null;

        var defaultAddress = preferredAddress
            ?? addresses.FirstOrDefault(a => a.IsDefault)
            ?? addresses.FirstOrDefault();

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

    public async Task<OrderCheckoutResult> PlaceOrderAsync(
        int userId,
        int addressId,
        string paymentMethod,
        CancellationToken ct)
    {
        var errors = new List<OrderCheckoutError>();

        if (!PaymentMethods.IsSupported(paymentMethod))
        {
            errors.Add(new OrderCheckoutError(
                nameof(CheckoutVM.PaymentMethod),
                "Choose a supported payment method."));
        }

        if (addressId <= 0)
        {
            errors.Add(new OrderCheckoutError(
                nameof(CheckoutVM.AddressId),
                "Please choose a delivery address."));
        }
        else
        {
            // Only addresses that belong to this user may be used, even if a crafted
            // form posts someone else's address id.
            var addressIsOwned = await _db.Addresses
                .AsNoTracking()
                .AnyAsync(a => a.AddressId == addressId && a.UserId == userId, ct);

            if (!addressIsOwned)
            {
                errors.Add(new OrderCheckoutError(
                    nameof(CheckoutVM.AddressId),
                    "Choose one of your saved delivery addresses."));
            }
        }

        var cart = await _db.Carts
            .Include(c => c.Items)
            .ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(c => c.UserId == userId, ct);

        if (cart is null || cart.Items.Count == 0)
        {
            errors.Add(new OrderCheckoutError(
                string.Empty,
                "Your cart is empty, so there is nothing to check out."));

            return new OrderCheckoutResult { Errors = errors };
        }

        foreach (var item in cart.Items)
        {
            if (item.Quantity <= 0)
            {
                errors.Add(new OrderCheckoutError(
                    string.Empty,
                    $"{item.Product.ProductName} has an invalid quantity in your cart."));
            }
            else if (!item.Product.Availability)
            {
                errors.Add(new OrderCheckoutError(
                    string.Empty,
                    $"{item.Product.ProductName} is not available right now."));
            }
            else if (item.Quantity > item.Product.StockQuantity)
            {
                errors.Add(new OrderCheckoutError(
                    string.Empty,
                    $"Only {item.Product.StockQuantity} \u00d7 {item.Product.ProductName} left in stock."));
            }
        }

        if (errors.Count > 0)
        {
            return new OrderCheckoutResult { Errors = errors };
        }

        var total = cart.Items.Sum(item => item.Product.Price * item.Quantity);

        var order = new Order
        {
            UserId = userId,
            AddressId = addressId,
            OrderDate = DateTime.UtcNow,
            // Cash orders are confirmed immediately; card orders wait for Stripe
            // to confirm the payment before PaymentController moves them on.
            OrderStatus = string.Equals(paymentMethod, PaymentMethods.CashOnDelivery, StringComparison.Ordinal)
                ? OrderStatuses.Confirmed
                : OrderStatuses.Pending,
            TotalAmount = total,
            Items = cart.Items.Select(item => new OrderItem
            {
                ProductId = item.ProductId,
                Quantity = item.Quantity,
                UnitPrice = item.Product.Price,
                Subtotal = item.Product.Price * item.Quantity,
            }).ToList(),
        };

        // Both methods start with a pending PAYMENT row. Card is updated by
        // PaymentController when Stripe reports success; cash is collected by the
        // rider and the admin manages the order status.
        order.Payments.Add(new Payment
        {
            PaymentMethod = paymentMethod,
            Amount = total,
            PaymentStatus = PaymentStatuses.Pending,
        });

        foreach (var item in cart.Items)
        {
            item.Product.StockQuantity -= item.Quantity;
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);

        _db.Orders.Add(order);
        // Checking out consumes the cart: deleting it also removes its CART_ITEM rows.
        _db.Carts.Remove(cart);

        await _db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return new OrderCheckoutResult
        {
            OrderId = order.OrderId,
            TotalAmount = total,
        };
    }
}
