using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using mini_project.Extensions;

namespace mini_project.ViewComponents;

/// <summary>
/// Renders the cart count bubble in the navigation. Signed-out visitors get
/// nothing, and the query runs only for a signed-in customer.
/// </summary>
public class CartBadgeViewComponent : ViewComponent
{
    private readonly DB _db;

    public CartBadgeViewComponent(DB db)
    {
        _db = db;
    }

    public async Task<IViewComponentResult> InvokeAsync(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Content(string.Empty);
        }

        var count = await _db.Carts
            .AsNoTracking()
            .Where(cart => cart.UserId == userId)
            .SelectMany(cart => cart.Items)
            .SumAsync(item => (int?)item.Quantity, cancellationToken) ?? 0;

        return View(count);
    }
}
