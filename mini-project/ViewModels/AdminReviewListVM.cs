namespace mini_project.ViewModels;

/// <summary>Paginated admin review-management page with rating and search filters.</summary>
public class AdminReviewListVM
{
    public IReadOnlyList<AdminReviewItemVM> Reviews { get; set; } = [];

    /// <summary>Current customer, product or comment search, when one is applied.</summary>
    public string? Search { get; set; }

    /// <summary>Selected star rating (1-5), or null for every rating.</summary>
    public int? Rating { get; set; }

    /// <summary>Review count per star rating across the whole table, ignoring filters.</summary>
    public IReadOnlyDictionary<int, int> RatingCounts { get; set; } = new Dictionary<int, int>();

    /// <summary>Reviews matching the current filters.</summary>
    public int TotalCount { get; set; }

    /// <summary>All reviews, ignoring filters.</summary>
    public int AllCount { get; set; }

    /// <summary>Mean star rating across all reviews, rounded for display.</summary>
    public double AverageRating { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; }

    public int TotalPages { get; set; }

    public bool HasPrevious => Page > 1;

    public bool HasNext => Page < TotalPages;

    public bool IsEmpty => TotalCount == 0;

    public bool HasSearch => !string.IsNullOrWhiteSpace(Search);

    public bool HasRatingFilter => Rating is not null;

    public bool IsFiltered => HasSearch || HasRatingFilter;

    public int CountFor(int rating) => RatingCounts.GetValueOrDefault(rating);
}
