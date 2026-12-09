using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using mini_project.Extensions;

namespace mini_project.Controllers;

/// <summary>
/// The signed-in customer's shopping cart: view, add, change quantity, remove
/// and clear. Writes are POST + antiforgery and follow PRG. Line totals and the
/// cart total are always derived from the current product price, never from the
/// posted form.
/// </summary>
[Authorize]
public class CartController : Controller
{
    private const int MaxQuantityPerItem = 99;

    private readonly DB _db;

    public CartController(DB db)
    {
        _db = db;
    }

    // ==============
    // View cart
    // ==============
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var cart = await _db.Carts
            .AsNoTracking()
            .Include(c => c.Items)
            .ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(c => c.UserId == userId, ct);

        return View(BuildCartVM(cart));
    }

    // ==============
    // Add a product
    // ==============
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(
        int productId,
        int quantity = 1,
        string? returnUrl = null,
        CancellationToken ct = default)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var product = await _db.Products
            .FirstOrDefaultAsync(p => p.ProductId == productId, ct);

        if (product is null || !product.Availability || product.StockQuantity <= 0)
        {
            TempData["Error"] = "That item is not available right now.";
            return BackToCartOr(returnUrl);
        }

        quantity = Math.Clamp(quantity, 1, MaxQuantityPerItem);

        var cart = await _db.Carts
            .Include(c => c.Items)
            .FirstOrDefaultAsync(c => c.UserId == userId, ct);

        if (cart is null)
        {
            cart = new Cart
            {
                UserId = userId.Value,
                CreatedAt = DateTime.UtcNow,
            };

            _db.Carts.Add(cart);
        }

        var item = cart.Items.FirstOrDefault(i => i.ProductId == productId);
        var currentQuantity = item?.Quantity ?? 0;
        var maxAllowed = Math.Min(product.StockQuantity, MaxQuantityPerItem);
        var newQuantity = Math.Min(currentQuantity + quantity, maxAllowed);

        if (newQuantity == currentQuantity)
        {
            TempData["Error"] = $"Your cart already holds the available quantity of {product.ProductName}.";
            return BackToCartOr(returnUrl);
        }

        if (item is null)
        {
            cart.Items.Add(new CartItem
            {
                ProductId = product.ProductId,
                Quantity = newQuantity,
                Subtotal = product.Price * newQuantity,
            });
        }
        else
        {
            item.Quantity = newQuantity;
            item.Subtotal = product.Price * newQuantity;
        }

        cart.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);

        TempData["Success"] = $"{product.ProductName} added to your cart.";

        return BackToCartOr(returnUrl);
    }

    // ==============
    // Change quantity
    // ==============
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateQuantity(int cartItemId, int quantity, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var cart = await _db.Carts
            .Include(c => c.Items)
            .ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(c => c.UserId == userId, ct);

        var item = cart?.Items.FirstOrDefault(i => i.CartItemId == cartItemId);
        if (cart is null || item is null)
        {
            // Usually a double submit or a stale tab: the line is already gone.
            TempData["Error"] = "That item is no longer in your cart.";
            return RedirectToAction(nameof(Index));
        }

        if (quantity <= 0 || !item.Product.Availability || item.Product.StockQuantity <= 0)
        {
            // Quantity 0 is the decrement button reaching the floor; an item
            // that went out of stock is dropped rather than left uncheckoutable.
            _db.CartItems.Remove(item);
            cart.Items.Remove(item);

            TempData["Error"] = quantity <= 0
                ? $"{item.Product.ProductName} was removed from your cart."
                : $"{item.Product.ProductName} is no longer available and was removed from your cart.";
        }
        else
        {
            var maxAllowed = Math.Min(item.Product.StockQuantity, MaxQuantityPerItem);
            var newQuantity = Math.Clamp(quantity, 1, maxAllowed);

            if (newQuantity != quantity)
            {
                TempData["Error"] = $"Only {maxAllowed} \u00d7 {item.Product.ProductName} available.";
            }

            item.Quantity = newQuantity;
            item.Subtotal = item.Product.Price * newQuantity;
        }

        if (cart.Items.Count == 0)
        {
            _db.Carts.Remove(cart);
        }
        else
        {
            cart.UpdatedAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync(ct);

        return RedirectToAction(nameof(Index));
    }

    // ==============
    // Remove one line
    // ==============
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int cartItemId, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var cart = await _db.Carts
            .Include(c => c.Items)
            .ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(c => c.UserId == userId, ct);

        var item = cart?.Items.FirstOrDefault(i => i.CartItemId == cartItemId);
        if (cart is null || item is null)
        {
            TempData["Error"] = "That item is no longer in your cart.";
            return RedirectToAction(nameof(Index));
        }

        _db.CartItems.Remove(item);
        cart.Items.Remove(item);

        if (cart.Items.Count == 0)
        {
            _db.Carts.Remove(cart);
        }
        else
        {
            cart.UpdatedAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync(ct);

        TempData["Success"] = $"{item.Product.ProductName} removed from your cart.";

        return RedirectToAction(nameof(Index));
    }

    // ==============
    // Empty the cart
    // ==============
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Clear(CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var cart = await _db.Carts
            .FirstOrDefaultAsync(c => c.UserId == userId, ct);

        if (cart is not null)
        {
            _db.Carts.Remove(cart);
            await _db.SaveChangesAsync(ct);
        }

        TempData["Success"] = "Your cart is now empty.";

        return RedirectToAction(nameof(Index));
    }

    // ==============
    // Helpers
    // ==============
    private static CartVM BuildCartVM(Cart? cart)
    {
        var items = cart?.Items
            .OrderBy(i => i.CartItemId)
            .Select(i => new CartItemVM
            {
                CartItemId = i.CartItemId,
                ProductId = i.ProductId,
                ProductName = i.Product.ProductName,
                ProductImage = i.Product.ProductImage,
                UnitPrice = i.Product.Price,
                Quantity = i.Quantity,
                Subtotal = i.Product.Price * i.Quantity,
                StockQuantity = i.Product.StockQuantity,
                IsAvailable = i.Product.Availability,
            })
            .ToList() ?? [];

        return new CartVM
        {
            Items = items,
            ItemCount = items.Sum(i => i.Quantity),
            TotalAmount = items.Sum(i => i.Subtotal),
        };
    }

    /// <summary>
    /// Returns to a caller-supplied page when it is a local URL (menu cards pass
    /// one), otherwise to the cart. Only local URLs are accepted, so the form
    /// cannot bounce the user to another site.
    /// </summary>
    private IActionResult BackToCartOr(string? returnUrl)
    {
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction(nameof(Index));
    }
}
