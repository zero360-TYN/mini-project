namespace mini_project.ViewModels;

/// <summary>A filtered, paginated page of the menu.</summary>
public class MenuVM
{
    public IReadOnlyList<MenuItemVM> Items { get; set; } = [];

    public IReadOnlyList<CategoryOptionVM> Categories { get; set; } = [];

    public int? SelectedCategoryId { get; set; }

    public string? Search { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; }

    public int TotalCount { get; set; }

    public int TotalPages { get; set; }

    public bool HasPreviousPage => Page > 1;

    public bool HasNextPage => Page < TotalPages;

    public bool IsEmpty => Items.Count == 0;

    public bool IsFiltered => SelectedCategoryId is not null || !string.IsNullOrWhiteSpace(Search);
}
