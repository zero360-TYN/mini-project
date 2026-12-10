namespace mini_project.ViewModels;

/// <summary>Paginated admin menu-management page.</summary>
public class AdminMenuListVM
{
    public IReadOnlyList<AdminMenuItemVM> Items { get; set; } = [];

    public IReadOnlyList<CategoryOptionVM> Categories { get; set; } = [];

    public int? SelectedCategoryId { get; set; }

    /// <summary>Current dish-name or description search, when one is applied.</summary>
    public string? Search { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; }

    /// <summary>Dishes matching the current filters.</summary>
    public int TotalCount { get; set; }

    public int TotalPages { get; set; }

    /// <summary>Dishes across the whole menu, ignoring the current filters.</summary>
    public int TotalDishes { get; set; }

    public int AvailableCount { get; set; }

    public int LowStockCount { get; set; }

    public int SoldOutCount { get; set; }

    public bool HasPrevious => Page > 1;

    public bool HasNext => Page < TotalPages;

    public bool IsEmpty => TotalCount == 0;

    public bool HasSearch => !string.IsNullOrWhiteSpace(Search);

    public bool HasCategory => SelectedCategoryId is not null;

    public bool IsFiltered => HasSearch || HasCategory;
}
