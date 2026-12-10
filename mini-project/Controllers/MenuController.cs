using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using mini_project.Constants;
using mini_project.Extensions;

namespace mini_project.Controllers;

/// <summary>
/// Public menu: browse dishes by category, search and open a dish. Adding to
/// the cart is owned by <see cref="CartController"/>; these pages only link to
/// it, so browsing never needs a signed-in user.
/// </summary>
public class MenuController : Controller
{
    private const int PageSize = 12;

    private readonly DB _db;

    public MenuController(DB db)
    {
        _db = db;
    }

    // ==============
    // Menu list
    // ==============
    [HttpGet]
    public async Task<IActionResult> Index(
        int? categoryId,
        string? search,
        int page = 1,
        CancellationToken ct = default)
    {
        var term = search?.Trim();

        // Unavailable dishes are delisted: they must not appear in the public
        // menu, search results or category counts. Sold-out dishes stay visible
        // with a "Sold out" label until an admin hides them as well.
        var products = _db.Products
            .AsNoTracking()
            .Where(p => p.Availability);

        if (categoryId is > 0)
        {
            products = products.Where(p => p.CategoryId == categoryId);
        }

        if (!string.IsNullOrEmpty(term))
        {
            var pattern = ToLikePattern(term);

            products = products.Where(p =>
                EF.Functions.Like(p.ProductName, pattern, "\\")
                || EF.Functions.Like(p.Description, pattern, "\\"));
        }

        var totalCount = await products.CountAsync(ct);
        var totalPages = (int)Math.Ceiling(totalCount / (double)PageSize);
        var currentPage = Math.Clamp(page, 1, Math.Max(1, totalPages));

        var items = await products
            .OrderBy(p => p.CategoryId)
            .ThenBy(p => p.ProductName)
            .Skip((currentPage - 1) * PageSize)
            .Take(PageSize)
            .Select(p => new MenuItemVM
            {
                ProductId = p.ProductId,
                ProductName = p.ProductName,
                Description = p.Description,
                Price = p.Price,
                ProductImage = p.ProductImage,
                StockQuantity = p.StockQuantity,
                LowStockThreshold = p.LowStockThreshold,
                Availability = p.Availability,
                CategoryName = p.Category.CategoryName,
            })
            .ToListAsync(ct);

        var categories = await _db.Categories
            .AsNoTracking()
            .Where(c => c.Products.Any(p => p.Availability))
            .OrderBy(c => c.CategoryName)
            .Select(c => new CategoryOptionVM
            {
                CategoryId = c.CategoryId,
                CategoryName = c.CategoryName,
                ProductCount = c.Products.Count(p => p.Availability),
            })
            .ToListAsync(ct);

        var vm = new MenuVM
        {
            Items = items,
            Categories = categories,
            SelectedCategoryId = categoryId is > 0 ? categoryId : null,
            Search = term,
            Page = currentPage,
            PageSize = PageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
        };

        return View(vm);
    }

    // ==============
    // Dish detail
    // ==============

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var product = await _db.Products.AsNoTracking().Where(p => p.ProductId == id && p.Availability).Select(p => new ProductDetailVM
            {
                ProductId = p.ProductId,
                ProductName = p.ProductName,
                Description = p.Description,
                Price = p.Price,
                ProductImage = p.ProductImage,
                StockQuantity = p.StockQuantity,
                LowStockThreshold = p.LowStockThreshold,
                Availability = p.Availability,
                CategoryId = p.CategoryId,
                CategoryName = p.Category.CategoryName,
                CategoryDescription = p.Category.Description,

                Reviews = p.Reviews.OrderByDescending(r => r.ReviewDate).Select(r => new ReviewItemVM
                    {
                        ReviewId = r.ReviewId,
                        UserName = r.User.Name,
                        Rating = r.Rating,
                        Comment = r.Comment,
                        ReviewDate = r.ReviewDate
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(ct);

        if (product is null)
        {
            return NotFound();
        }

        // Only logged-in customers need eligible review orders.
        var userId = User.GetUserId();

        if (userId is not null)
        {
            var eligibleOrders = await _db.Orders
                .AsNoTracking()
                .Where(o =>
                    o.UserId == userId.Value
                    && o.OrderStatus == OrderStatuses.Delivered
                    && o.Items.Any(i => i.ProductId == id)
                    && !_db.Reviews.Any(r =>
                        r.UserId == userId.Value
                        && r.OrderId == o.OrderId
                        && r.ProductId == id))
                .Select(o => o.OrderId)
                .ToListAsync(ct);

            product.EligibleOrderIds = eligibleOrders;
        }

        return View(product);
    }


    // ==============
    // Helpers
    // ==============
    /// <summary>
    /// Escapes LIKE wildcards so a search for "%" or "_" matches those literal
    /// characters instead of turning into a match-everything pattern.
    /// </summary>
    private static string ToLikePattern(string term)
    {
        var escaped = term
            .Replace("\\", "\\\\")
            .Replace("%", "\\%")
            .Replace("_", "\\_");

        return $"%{escaped}%";
    }
}
