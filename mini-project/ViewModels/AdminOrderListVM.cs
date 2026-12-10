namespace mini_project.ViewModels;

/// <summary>A paginated page of orders for the admin order-management screen.</summary>
public class AdminOrderListVM
{
    public IReadOnlyList<AdminOrderItemVM> Orders { get; set; } = [];

    public IReadOnlyList<AdminStatusOptionVM> OrderStatusOptions { get; set; } = [];

    public IReadOnlyList<AdminStatusOptionVM> PaymentStatusOptions { get; set; } = [];

    public IReadOnlyList<AdminDriverOptionVM> DriverOptions { get; set; } = [];

    public bool HasAvailableDrivers => DriverOptions.Any(driver => driver.IsAvailable);

    public int Page { get; set; } = 1;

    public int PageSize { get; set; }

    public int TotalCount { get; set; }

    public int TotalPages { get; set; }

    public bool HasPreviousPage => Page > 1;

    public bool HasNextPage => Page < TotalPages;

    public bool IsEmpty => Orders.Count == 0;
}
