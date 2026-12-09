using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using mini_project.Constants;
using mini_project.Extensions;

namespace mini_project.ViewComponents;

/// <summary>
/// Renders the navigation delivery-location pill and the address data used by
/// the SweetAlert2 picker. Signed-out visitors only see the shop's default
/// suburb, while signed-in customers see their saved addresses.
/// </summary>
public class LocationPillViewComponent : ViewComponent
{
    private readonly DB _db;

    public LocationPillViewComponent(DB db)
    {
        _db = db;
    }

    public async Task<IViewComponentResult> InvokeAsync(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId is null)
        {
            return View(new LocationPillVM());
        }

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
            .ToListAsync(cancellationToken);

        var selected = addresses.FirstOrDefault(a => a.AddressId == DeliveryAddressCookie.Read(Request))
            ?? addresses.FirstOrDefault(a => a.IsDefault)
            ?? addresses.FirstOrDefault();

        var vm = new LocationPillVM
        {
            IsAuthenticated = true,
            Addresses = addresses,
            SelectedAddressId = selected?.AddressId,
            Postcode = selected?.Postcode ?? string.Empty,
            City = selected?.City ?? "Add delivery address",
        };

        return View(vm);
    }
}
