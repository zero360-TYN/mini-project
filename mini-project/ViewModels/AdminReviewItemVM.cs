namespace mini_project.ViewModels;

/// <summary>One customer review on the admin review-management page.</summary>
public class AdminReviewItemVM
{
    public int ReviewId { get; set; }

    public int OrderId { get; set; }

    public int ProductId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public string CustomerName { get; set; } = string.Empty;

    public string CustomerEmail { get; set; } = string.Empty;

    public int Rating { get; set; }

    public string Comment { get; set; } = string.Empty;

    /// <summary>Asia/Kuala_Lumpur time, ready for display.</summary>
    public DateTime ReviewDate { get; set; }
}
