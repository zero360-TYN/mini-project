namespace mini_project.ViewModels;

/// <summary>Paginated admin category-management page.</summary>
public class AdminCategoryListVM
{
    public IReadOnlyList<AdminCategoryItemVM> Categories { get; set; } = [];

    /// <summary>Current category-name or description search, when one is applied.</summary>
    public string? Search { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; }

    /// <summary>Categories matching the current search.</summary>
    public int TotalCount { get; set; }

    public int TotalPages { get; set; }

    /// <summary>Categories across the whole menu, ignoring the search.</summary>
    public int TotalCategories { get; set; }

    /// <summary>Categories with no dishes yet.</summary>
    public int EmptyCategoryCount { get; set; }

    public bool HasPrevious => Page > 1;

    public bool HasNext => Page < TotalPages;

    public bool IsEmpty => TotalCount == 0;

    public bool HasSearch => !string.IsNullOrWhiteSpace(Search);
}
