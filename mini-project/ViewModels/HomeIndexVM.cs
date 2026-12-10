namespace mini_project.ViewModels;

/// <summary>Data shown on the public home page.</summary>
public class HomeIndexVM
{
    public IReadOnlyList<HomeFeaturedDishVM> FeaturedDishes { get; set; } = [];

    public IReadOnlyList<CategoryOptionVM> Categories { get; set; } = [];

    public int AvailableDishCount { get; set; }

    public double? AverageRating { get; set; }

    public int ReviewCount { get; set; }

    public string RatingDisplay => AverageRating is null
        ? "New"
        : AverageRating.Value.ToString("0.0");

    public bool HasReviews => ReviewCount > 0;
}
