namespace mini_project.ViewModels;

/// <summary>A page of the signed-in customer's orders, newest first.</summary>
public class OrderHistoryVM
{
    public IReadOnlyList<OrderHistoryItemVM> Orders { get; set; } = [];

    public int Page { get; set; } = 1;

    public int PageSize { get; set; }

    public int TotalCount { get; set; }

    public int TotalPages { get; set; }

    public bool HasPreviousPage => Page > 1;

    public bool HasNextPage => Page < TotalPages;

    public bool IsEmpty => Orders.Count == 0;
}
