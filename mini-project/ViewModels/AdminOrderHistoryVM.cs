namespace mini_project.ViewModels;

/// <summary>A paginated page of finished orders for the admin order history.</summary>
public class AdminOrderHistoryVM
{
    public IReadOnlyList<AdminOrderHistoryItemVM> Orders { get; set; } = [];

    public IReadOnlyList<OrderFilterOptionVM> Filters { get; set; } = [];

    public string Filter { get; set; } = string.Empty;

    public int Page { get; set; } = 1;

    public int PageSize { get; set; }

    public int TotalCount { get; set; }

    public int TotalPages { get; set; }

    public bool HasPreviousPage => Page > 1;

    public bool HasNextPage => Page < TotalPages;

    public bool IsEmpty => Orders.Count == 0;
}
