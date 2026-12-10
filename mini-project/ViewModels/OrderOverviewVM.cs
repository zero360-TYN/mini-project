using mini_project.Constants;

namespace mini_project.ViewModels;

/// <summary>A page of the customer's delivery dashboard with filter tabs.</summary>
public class OrderOverviewVM
{
    public IReadOnlyList<OrderOverviewItemVM> Orders { get; set; } = [];

    public IReadOnlyList<OrderFilterOptionVM> Filters { get; set; } = [];

    public string Filter { get; set; } = OrderFilters.Active;

    public int Page { get; set; } = 1;

    public int PageSize { get; set; }

    public int TotalCount { get; set; }

    public int TotalPages { get; set; }

    public bool HasPreviousPage => Page > 1;

    public bool HasNextPage => Page < TotalPages;

    public bool IsEmpty => Orders.Count == 0;

    public string FilterLabel => OrderFilters.GetLabel(Filter);
}
