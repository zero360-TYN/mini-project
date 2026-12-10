
using System.ComponentModel.DataAnnotations;

namespace mini_project.ViewModels;

public class ReviewCreateVM
{
    public int ProductId { get; set; }

    public int OrderId { get; set; }

    [Required(ErrorMessage = "Please select a rating.")]
    [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5.")]
    public int Rating { get; set; }

    [Required(ErrorMessage = "Please enter a comment.")]
    [StringLength(1000, ErrorMessage = "Comment cannot exceed 1000 characters.")]
    public string Comment { get; set; } = string.Empty;
}
