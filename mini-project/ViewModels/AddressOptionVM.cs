namespace mini_project.ViewModels;

/// <summary>A saved delivery address offered for selection at checkout.</summary>
public class AddressOptionVM
{
    public int AddressId { get; set; }

    public string RecipientName { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public string AddressLine { get; set; } = string.Empty;

    public string City { get; set; } = string.Empty;

    public string Postcode { get; set; } = string.Empty;

    public string State { get; set; } = string.Empty;

    public bool IsDefault { get; set; }

    public string FullAddress => $"{AddressLine}, {Postcode} {City}, {State}";
}
