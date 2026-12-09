namespace mini_project.ViewModels;

/// <summary>
/// Data for the navigation delivery-location pill and the SweetAlert2 address
/// picker it opens. Signed-out visitors get no saved addresses.
/// </summary>
public class LocationPillVM
{
    public bool IsAuthenticated { get; set; }

    public int? SelectedAddressId { get; set; }

    public string Postcode { get; set; } = "50450";

    public string City { get; set; } = "Kuala Lumpur";

    public IReadOnlyList<AddressOptionVM> Addresses { get; set; } = [];

    public string DisplayValue => string.IsNullOrWhiteSpace(Postcode)
        ? City
        : $"{Postcode} \u00b7 {City}";

    public bool HasAddresses => Addresses.Count > 0;
}
