using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using mini_project.Constants;
using mini_project.Extensions;

namespace mini_project.Controllers;

/// <summary>
/// The signed-in customer's address book: list, create, edit, delete, choose a
/// default, and remember which address the navigation picker is delivering to.
/// Every query is scoped to the current user.
/// </summary>
[Authorize]
public class AddressController : Controller
{
    private const int PageSize = 6;

    private readonly DB _db;
    private readonly IConfiguration _configuration;

    public AddressController(DB db, IConfiguration configuration)
    {
        _db = db;
        _configuration = configuration;
    }

    // ==============
    // Address book
    // ==============
    [HttpGet]
    public async Task<IActionResult> Index(int page = 1, CancellationToken ct = default)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var query = _db.Addresses
            .AsNoTracking()
            .Where(a => a.UserId == userId);

        var totalCount = await query.CountAsync(ct);
        var totalPages = (int)Math.Ceiling(totalCount / (double)PageSize);
        var currentPage = Math.Clamp(page, 1, Math.Max(1, totalPages));

        var addresses = await query
            .OrderByDescending(a => a.IsDefault)
            .ThenBy(a => a.AddressId)
            .Skip((currentPage - 1) * PageSize)
            .Take(PageSize)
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

        var selectedAddressId = DeliveryAddressCookie.Read(Request)
            ?? addresses.FirstOrDefault(a => a.IsDefault)?.AddressId
            ?? addresses.FirstOrDefault()?.AddressId
            ?? 0;

        return View(new AddressListVM
        {
            Addresses = addresses,
            SelectedAddressId = selectedAddressId,
            Page = currentPage,
            PageSize = PageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
        });
    }

    // ==============
    // Create / edit
    // ==============
    [HttpGet]
    public async Task<IActionResult> Edit(int? id, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Challenge();
        }

        SetMapApiKey();

        if (id is not int addressId)
        {
            return View(new AddressFormVM
            {
                IsDefault = !await _db.Addresses.AnyAsync(a => a.UserId == userId, ct),
            });
        }

        var address = await _db.Addresses
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.AddressId == addressId && a.UserId == userId, ct);

        if (address is null)
        {
            return NotFound();
        }

        return View(ToFormVM(address));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(AddressFormVM vm, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            SetMapApiKey();
            return View(vm);
        }

        Address address;

        if (vm.AddressId > 0)
        {
            var existing = await _db.Addresses
                .FirstOrDefaultAsync(a => a.AddressId == vm.AddressId && a.UserId == userId, ct);

            if (existing is null)
            {
                return NotFound();
            }

            address = existing;
        }
        else
        {
            address = new Address { UserId = userId.Value };
            _db.Addresses.Add(address);
        }

        address.RecipientName = vm.RecipientName.Trim();
        address.Phone = vm.Phone.Trim();
        address.AddressLine = vm.AddressLine.Trim();
        address.City = vm.City.Trim();
        address.Postcode = vm.Postcode.Trim();
        address.State = vm.State.Trim();
        address.Latitude = vm.Latitude;
        address.Longitude = vm.Longitude;

        var otherAddresses = await _db.Addresses
            .Where(a => a.UserId == userId && a.AddressId != address.AddressId)
            .ToListAsync(ct);

        if (vm.IsDefault)
        {
            // Only one address can be the default.
            foreach (var other in otherAddresses)
            {
                other.IsDefault = false;
            }

            address.IsDefault = true;
        }
        else
        {
            address.IsDefault = false;

            // Keep exactly one default: the first saved address always becomes
            // the default, and unsetting the current default promotes another.
            if (otherAddresses.Count == 0)
            {
                address.IsDefault = true;
            }
            else if (!otherAddresses.Any(a => a.IsDefault))
            {
                otherAddresses
                    .OrderBy(a => a.AddressId)
                    .First()
                    .IsDefault = true;
            }
        }

        await _db.SaveChangesAsync(ct);

        // A newly saved address becomes the one the navigation is delivering to.
        Response.Cookies.Append(
            DeliveryAddressCookie.Name,
            address.AddressId.ToString(CultureInfo.InvariantCulture),
            DeliveryAddressCookie.CreateOptions());

        TempData["Success"] = vm.AddressId > 0
            ? "Delivery address updated."
            : "Delivery address added.";

        return RedirectToAction(nameof(Index));
    }

    // ==============
    // Delete
    // ==============
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var address = await _db.Addresses
            .FirstOrDefaultAsync(a => a.AddressId == id && a.UserId == userId, ct);

        if (address is null)
        {
            return NotFound();
        }

        // ORDERS -> ADDRESS uses Restrict so order history keeps its delivery
        // address. Tell the customer instead of letting the database throw.
        if (await _db.Orders.AnyAsync(o => o.AddressId == id, ct))
        {
            TempData["Error"] = "This address is used by a past order, so it cannot be deleted. You can edit it instead.";
            return RedirectToAction(nameof(Index));
        }

        var wasDefault = address.IsDefault;
        _db.Addresses.Remove(address);
        await _db.SaveChangesAsync(ct);

        if (wasDefault)
        {
            var next = await _db.Addresses
                .Where(a => a.UserId == userId)
                .OrderBy(a => a.AddressId)
                .FirstOrDefaultAsync(ct);

            if (next is not null)
            {
                next.IsDefault = true;
                await _db.SaveChangesAsync(ct);
            }
        }

        if (DeliveryAddressCookie.Read(Request) == id)
        {
            Response.Cookies.Delete(DeliveryAddressCookie.Name);
        }

        TempData["Success"] = "Delivery address deleted.";
        return RedirectToAction(nameof(Index));
    }

    // ==============
    // Default address
    // ==============
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetDefault(int id, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var addresses = await _db.Addresses
            .Where(a => a.UserId == userId)
            .ToListAsync(ct);

        var address = addresses.FirstOrDefault(a => a.AddressId == id);
        if (address is null)
        {
            return NotFound();
        }

        foreach (var item in addresses)
        {
            item.IsDefault = item.AddressId == id;
        }

        await _db.SaveChangesAsync(ct);

        Response.Cookies.Append(
            DeliveryAddressCookie.Name,
            id.ToString(CultureInfo.InvariantCulture),
            DeliveryAddressCookie.CreateOptions());

        TempData["Success"] = "Default delivery address updated.";
        return RedirectToAction(nameof(Index));
    }

    // ==============
    // Navigation picker
    // ==============
    /// <summary>
    /// Remembers the address chosen in the navigation popup. Called with fetch
    /// from address-book.js, so it answers with JSON; plain form posts from the
    /// address book are redirected back to the list.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Select(int id, string? returnUrl, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var address = await _db.Addresses
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.AddressId == id && a.UserId == userId, ct);

        if (address is null)
        {
            return NotFound(new { ok = false, message = "That delivery address could not be found." });
        }

        Response.Cookies.Append(
            DeliveryAddressCookie.Name,
            address.AddressId.ToString(CultureInfo.InvariantCulture),
            DeliveryAddressCookie.CreateOptions());

        var wantsJson = Request.Headers.Accept
            .ToString()
            .Contains("application/json", StringComparison.OrdinalIgnoreCase);

        if (!wantsJson)
        {
            if (Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl!);
            }

            return RedirectToAction(nameof(Index));
        }

        return Json(new
        {
            ok = true,
            addressId = address.AddressId,
            postcode = address.Postcode,
            city = address.City,
            displayValue = $"{address.Postcode} \u00b7 {address.City}",
            fullAddress = $"{address.AddressLine}, {address.Postcode} {address.City}, {address.State}",
        });
    }

    // ==============
    // Helpers
    // ==============
    private void SetMapApiKey()
    {
        ViewData["GoogleMapsApiKey"] = _configuration["Google:ApiKey"];
    }

    private static AddressFormVM ToFormVM(Address address)
    {
        // Older rows may have no coordinates; fall back to central Kuala Lumpur
        // so the map still opens somewhere useful.
        var hasCoordinates = address.Latitude != 0m || address.Longitude != 0m;

        return new AddressFormVM
        {
            AddressId = address.AddressId,
            RecipientName = address.RecipientName,
            Phone = address.Phone,
            AddressLine = address.AddressLine,
            City = address.City,
            Postcode = address.Postcode,
            State = address.State,
            Latitude = hasCoordinates ? address.Latitude : 3.1390m,
            Longitude = hasCoordinates ? address.Longitude : 101.6869m,
            IsDefault = address.IsDefault,
        };
    }
}
