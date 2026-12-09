using System.ComponentModel.DataAnnotations;

namespace mini_project.ViewModels;

/// <summary>
/// Create/edit form for one saved delivery address. Latitude and longitude are
/// filled by the Google Maps picker on the client and validated against the
/// rough bounds of Malaysia on the server.
/// </summary>
public class AddressFormVM
{
    public int AddressId { get; set; }

    [Required(ErrorMessage = "Enter the recipient's name.")]
    [StringLength(100)]
    [Display(Name = "Recipient name")]
    public string RecipientName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a contact number.")]
    [StringLength(20)]
    [Phone(ErrorMessage = "Enter a valid phone number.")]
    [Display(Name = "Phone number")]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the street and unit details.")]
    [StringLength(255)]
    [Display(Name = "Address line")]
    public string AddressLine { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the city.")]
    [StringLength(100)]
    public string City { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the postcode.")]
    [StringLength(10)]
    [RegularExpression(@"^\d{5}$", ErrorMessage = "Enter a 5-digit Malaysian postcode.")]
    public string Postcode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the state or federal territory.")]
    [StringLength(50)]
    public string State { get; set; } = string.Empty;

    [Range(0.8, 7.5, ErrorMessage = "Pick the address on the map inside Malaysia.")]
    public decimal Latitude { get; set; } = 3.1390m;

    [Range(99.5, 119.5, ErrorMessage = "Pick the address on the map inside Malaysia.")]
    public decimal Longitude { get; set; } = 101.6869m;

    [Display(Name = "Use as my default delivery address")]
    public bool IsDefault { get; set; }

    public bool IsNew => AddressId == 0;
}
