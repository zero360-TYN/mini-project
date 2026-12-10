using mini_project.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using mini_project.ViewModels;

namespace mini_project.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly DB _db;

    public AdminController(DB db)
    {
        _db = db;
    }

    public IActionResult Index()
    {
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Orders(CancellationToken ct)
    {
        var orders = await _db.Orders
            .AsNoTracking()
            .OrderByDescending(o => o.OrderDate)
            .Select(o => new AdminOrderVM
            {
                OrderId = o.OrderId,
                CustomerName = o.User.Name,
                CustomerEmail = o.User.Email,
                OrderDate = o.OrderDate,
                TotalAmount = o.TotalAmount,
                OrderStatus = o.OrderStatus,

                RecipientName = o.Address.RecipientName,
                Phone = o.Address.Phone,
                AddressLine = o.Address.AddressLine,
                City = o.Address.City,
                Postcode = o.Address.Postcode,
                State = o.Address.State,

                Items = o.Items.Select(i => new AdminOrderLineVM
                {
                    ProductName = i.Product.ProductName,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice,
                    Subtotal = i.Subtotal
                }).ToList()
            })
            .ToListAsync(ct);

        return View(orders);
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateOrderStatus(
        int id,
        string status,
        CancellationToken ct)
    {
        var validStatuses = new[]
        {
        OrderStatuses.Pending,
        OrderStatuses.Confirmed,
        OrderStatuses.Preparing,
        OrderStatuses.ReadyForPickup,
        OrderStatuses.OutForDelivery,
        OrderStatuses.Delivered,
        OrderStatuses.Cancelled
    };

        if (!validStatuses.Contains(status, StringComparer.Ordinal))
        {
            TempData["Error"] = "Invalid order status.";
            return RedirectToAction(nameof(Orders));
        }

        var order = await _db.Orders
            .FirstOrDefaultAsync(o => o.OrderId == id, ct);

        if (order == null)
        {
            return NotFound();
        }

        order.OrderStatus = status;

        await _db.SaveChangesAsync(ct);

        TempData["Success"] = $"Order #{id} status updated successfully.";

        return RedirectToAction(nameof(Orders));
    }

}
