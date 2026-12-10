using System.ComponentModel.DataAnnotations;

namespace mini_project.ViewModels;

/// <summary>Create/edit form for one menu category.</summary>
public class AdminCategoryFormVM
{
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Enter the category name.")]
    [StringLength(100)]
    [Display(Name = "Category name")]
    public string CategoryName { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Description")]
    public string Description { get; set; } = string.Empty;

    /// <summary>Dishes assigned to this category; shown while editing.</summary>
    public int ProductCount { get; set; }

    public bool IsNew => CategoryId == 0;

    public bool HasProducts => ProductCount > 0;
}
