using System.ComponentModel.DataAnnotations;

namespace mini_project.ViewModels;

/// <summary>Create/edit form for one dish on the menu.</summary>
public class AdminMenuItemFormVM
{
    public int ProductId { get; set; }

    [Required(ErrorMessage = "Enter the dish name.")]
    [StringLength(100)]
    [Display(Name = "Dish name")]
    public string ProductName { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Choose a category.")]
    [Display(Name = "Category")]
    public int CategoryId { get; set; }

    [StringLength(500)]
    [Display(Name = "Description")]
    public string Description { get; set; } = string.Empty;

    [Range(
        typeof(decimal),
        "0.01",
        "9999.99",
        ErrorMessage = "Enter a price between RM 0.01 and RM 9999.99.")]
    [Display(Name = "Price (RM)")]
    public decimal Price { get; set; }

    [Range(0, 100000, ErrorMessage = "Stock must be between 0 and 100000.")]
    [Display(Name = "Stock quantity")]
    public int StockQuantity { get; set; }

    [Range(0, 100000, ErrorMessage = "The low-stock threshold must be between 0 and 100000.")]
    [Display(Name = "Low-stock threshold")]
    public int LowStockThreshold { get; set; } = 5;

    /// <summary>
    /// Existing image path under wwwroot/images. Kept unchanged when no new
    /// file is uploaded, and posted back as a hidden field.
    /// </summary>
    public string? ProductImage { get; set; }

    /// <summary>Optional replacement image; validated and stored by the controller.</summary>
    [Display(Name = "Dish image")]
    public IFormFile? ImageFile { get; set; }

    public string CurrentImagePath => string.IsNullOrWhiteSpace(ProductImage) ? "logo.png" : ProductImage;

    [Display(Name = "Available to order")]
    public bool Availability { get; set; } = true;

    /// <summary>Dropdown choices loaded by the controller; never posted back.</summary>
    public IReadOnlyList<CategoryOptionVM> Categories { get; set; } = [];

    public bool IsNew => ProductId == 0;
}
