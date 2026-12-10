namespace mini_project.ViewModels;

/// <summary>One category card on the admin category-management page.</summary>
public class AdminCategoryItemVM
{
    public int CategoryId { get; set; }

    public string CategoryName { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public int ProductCount { get; set; }

    public int AvailableProductCount { get; set; }

    /// <summary>True while dishes use this category, which makes it undeletable.</summary>
    public bool HasProducts => ProductCount > 0;
}
