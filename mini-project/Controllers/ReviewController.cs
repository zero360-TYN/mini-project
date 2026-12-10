
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using mini_project.Constants;
using mini_project.Extensions;
using mini_project.Models;
using mini_project.ViewModels;

namespace mini_project.Controllers;

[Authorize]
public class ReviewController : Controller
{
    private readonly DB _db;

    public ReviewController(DB db)
    {
        _db = db;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        ReviewCreateVM vm,
        CancellationToken ct)
    {
        var userId = User.GetUserId();

        if (userId is null)
        {
            return Challenge();
        }

        // Validate the submitted rating and comment.
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Please provide a valid rating and comment.";
            return RedirectToAction("Details", "Menu",
                new { id = vm.ProductId });
        }

        // The order must belong to this customer,
        // be delivered, and contain the selected product.
        var validOrder = await _db.Orders.AnyAsync(o =>
            o.OrderId == vm.OrderId
            && o.UserId == userId.Value
            && o.OrderStatus == OrderStatuses.Delivered
            && o.Items.Any(i => i.ProductId == vm.ProductId),
            ct);

        if (!validOrder)
        {
            TempData["Error"] =
                "You can only review products from your delivered orders.";

            return RedirectToAction("Details", "Menu",
                new { id = vm.ProductId });
        }

        // Prevent duplicate reviews for the same product and order.
        var alreadyReviewed = await _db.Reviews.AnyAsync(r =>
            r.UserId == userId.Value
            && r.OrderId == vm.OrderId
            && r.ProductId == vm.ProductId,
            ct);

        if (alreadyReviewed)
        {
            TempData["Error"] =
                "You have already reviewed this product for this order.";

            return RedirectToAction("Details", "Menu",
                new { id = vm.ProductId });
        }

        var review = new Review
        {
            UserId = userId.Value,
            ProductId = vm.ProductId,
            OrderId = vm.OrderId,
            Rating = vm.Rating,
            Comment = vm.Comment.Trim(),
            ReviewDate = DateTime.UtcNow
        };

        _db.Reviews.Add(review);

        await _db.SaveChangesAsync(ct);

        TempData["Success"] = "Your review has been submitted successfully!";

        return RedirectToAction("Details", "Menu",
            new { id = vm.ProductId });
    }
}
