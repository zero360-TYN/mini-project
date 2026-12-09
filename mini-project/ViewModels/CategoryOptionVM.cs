namespace mini_project.ViewModels;

/// <summary>A category chip on the menu filter bar.</summary>
public class CategoryOptionVM
{
    public int CategoryId { get; set; }

    public string CategoryName { get; set; } = string.Empty;

    public int ProductCount { get; set; }
}
