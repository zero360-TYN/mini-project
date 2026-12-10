using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace mini_project.Controllers;

public class HomeController : Controller
{
    private const int FeaturedDishCount = 4;

    private readonly DB _db;

    public HomeController(DB db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct = default)
    {
        // Only dishes customers can currently order feed the storefront.
        var availableDishes = _db.Products
            .AsNoTracking()
            .Where(p => p.Availability);

        var featuredDishes = await availableDishes
            .Where(p => p.StockQuantity > 0)
            .OrderByDescending(p => p.Reviews.Count)
            .ThenBy(p => p.ProductId)
            .Take(FeaturedDishCount)
            .Select(p => new HomeFeaturedDishVM
            {
                ProductId = p.ProductId,
                ProductName = p.ProductName,
                Description = p.Description,
                Price = p.Price,
                ProductImage = p.ProductImage,
                CategoryName = p.Category.CategoryName,
                StockQuantity = p.StockQuantity,
                LowStockThreshold = p.LowStockThreshold,
                Availability = p.Availability,
                AverageRating = p.Reviews.Any()
                    ? p.Reviews.Average(r => (double)r.Rating)
                    : null,
                ReviewCount = p.Reviews.Count,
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

        var availableDishCount = await availableDishes.CountAsync(ct);
        var reviewCount = await _db.Reviews.AsNoTracking().CountAsync(ct);

        double? averageRating = null;

        if (reviewCount > 0)
        {
            averageRating = await _db.Reviews
                .AsNoTracking()
                .AverageAsync(r => (double)r.Rating, ct);
        }

        var vm = new HomeIndexVM
        {
            FeaturedDishes = featuredDishes,
            Categories = categories,
            AvailableDishCount = availableDishCount,
            AverageRating = averageRating,
            ReviewCount = reviewCount,
        };

        return View(vm);
    }
}
