namespace mini_project.ViewModels;

/// <summary>Paginated admin driver-management page.</summary>
public class AdminDriverListVM
{
    public IReadOnlyList<AdminDriverItemVM> Drivers { get; set; } = [];

    /// <summary>Current name, phone or vehicle search, when one is applied.</summary>
    public string? Search { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; }

    /// <summary>Drivers matching the current search.</summary>
    public int TotalCount { get; set; }

    public int TotalPages { get; set; }

    /// <summary>Available drivers across the whole fleet, ignoring the search.</summary>
    public int AvailableCount { get; set; }

    /// <summary>Drivers on an active delivery across the whole fleet, ignoring the search.</summary>
    public int BusyCount { get; set; }

    public bool HasPrevious => Page > 1;

    public bool HasNext => Page < TotalPages;

    public bool IsEmpty => TotalCount == 0;

    public bool HasSearch => !string.IsNullOrWhiteSpace(Search);
}
