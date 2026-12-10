namespace mini_project.ViewModels;

/// <summary>
/// Data for the navigation delivery-location pill and the SweetAlert2 address
/// picker it opens. Signed-out visitors get no saved addresses.
/// </summary>
public class LocationPillVM
{
    public bool IsAuthenticated { get; set; }

    public int? SelectedAddressId { get; set; }

    public string Postcode { get; set; } = string.Empty;

    public string City { get; set; } = string.Empty;

    public IReadOnlyList<AddressOptionVM> Addresses { get; set; } = [];

    public string DisplayValue
    {
        get
        {
            // Never show a fake address: guests are asked to set a location and
            // signed-in customers without a saved address are asked to add one.
            if (!IsAuthenticated)
            {
                return "Set location";
            }

            if (!HasAddresses || string.IsNullOrWhiteSpace(City))
            {
                return "Add address";
            }

            return string.IsNullOrWhiteSpace(Postcode)
                ? City
                : $"{Postcode} \u00b7 {City}";
        }
    }

    public bool HasAddresses => Addresses.Count > 0;

    public bool IsEmpty => !HasAddresses;
}
