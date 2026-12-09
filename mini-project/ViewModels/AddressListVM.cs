namespace mini_project.ViewModels;

/// <summary>Paginated address book page.</summary>
public class AddressListVM
{
    public IReadOnlyList<AddressOptionVM> Addresses { get; set; } = [];

    public int SelectedAddressId { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; }

    public int TotalCount { get; set; }

    public int TotalPages { get; set; }

    public bool HasPrevious => Page > 1;

    public bool HasNext => Page < TotalPages;
}
