
namespace mini_project.ViewModels;

public class ReviewItemVM
{
    public int ReviewId { get; set; }

    public string UserName { get; set; } = string.Empty;

    public int Rating { get; set; }

    public string Comment { get; set; } = string.Empty;

    public DateTime ReviewDate { get; set; }
}
