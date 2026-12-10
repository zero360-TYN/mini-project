using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using mini_project.ViewModels;
using mini_project.Constants;
using mini_project.Services;

namespace mini_project.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private const int OrdersPageSize = 15;
    private const int DriversPageSize = 12;
    private const int ReviewsPageSize = 10;
    private const int MinReviewRating = 1;
    private const int MaxReviewRating = 5;

    private static readonly TimeZoneInfo KualaLumpurTimeZone = ResolveKualaLumpurTimeZone();

    private readonly DB _db;
    private readonly IDeliveryService _delivery;

    public AdminController(DB db, IDeliveryService delivery)
    {
        _db = db;
        _delivery = delivery;
    }

    public IActionResult Index()
    {
        return View();
    }

    // ==============
    // Orders
    // ==============
    [HttpGet]
    public async Task<IActionResult> Orders(int page = 1, CancellationToken ct = default)
    {
        var ordersQuery = _db.Orders
            .AsNoTracking()
            // The admin board is a work queue: hide cancelled orders and orders
            // that are both delivered and paid. A delivered cash order with a
            // pending payment stays visible so an admin can record the cash.
            .Where(o => o.OrderStatus != OrderStatuses.Cancelled
                && !(o.OrderStatus == OrderStatuses.Delivered
                    && o.Payments.Any(p => p.PaymentStatus == PaymentStatuses.Successful)));

        var totalCount = await ordersQuery.CountAsync(ct);
        var totalPages = (int)Math.Ceiling(totalCount / (double)OrdersPageSize);
        var currentPage = Math.Clamp(page, 1, Math.Max(1, totalPages));

        var orders = await ordersQuery
            .OrderByDescending(o => o.OrderDate)
            .ThenByDescending(o => o.OrderId)
            .Skip((currentPage - 1) * OrdersPageSize)
            .Take(OrdersPageSize)
            .Select(o => new AdminOrderItemVM
            {
                OrderId = o.OrderId,
                OrderDate = o.OrderDate,
                CustomerName = o.User.Name,
                CustomerEmail = o.User.Email,
                TotalAmount = o.TotalAmount,
                OrderStatus = o.OrderStatus,
                PaymentMethod = o.Payments
                    .OrderByDescending(p => p.PaymentId)
                    .Select(p => p.PaymentMethod)
                    .FirstOrDefault(),
                PaymentStatus = o.Payments
                    .OrderByDescending(p => p.PaymentId)
                    .Select(p => p.PaymentStatus)
                    .FirstOrDefault(),
                PaymentDate = o.Payments
                    .OrderByDescending(p => p.PaymentId)
                    .Select(p => p.PaymentDate)
                    .FirstOrDefault(),
                DeliveryStatus = o.Delivery != null ? o.Delivery.DeliveryStatus : null,
                DriverName = o.Delivery != null ? o.Delivery.Driver.DriverName : null,
                DriverPhone = o.Delivery != null ? o.Delivery.Driver.Phone : null,
                VehicleNumber = o.Delivery != null ? o.Delivery.Driver.VehicleNumber : null,
                PickupTime = o.Delivery != null ? o.Delivery.PickupTime : null,
            })
            .ToListAsync(ct);

        foreach (var order in orders)
        {
            order.OrderDate = ToKualaLumpur(order.OrderDate);

            if (order.PaymentDate is not null)
            {
                order.PaymentDate = ToKualaLumpur(order.PaymentDate.Value);
            }

            if (order.PickupTime is not null)
            {
                order.PickupTime = ToKualaLumpur(order.PickupTime.Value);
            }
        }

        var busyDrivers = await _db.Deliveries
            .AsNoTracking()
            .Where(delivery => DeliveryStatuses.ActiveStatuses.Contains(delivery.DeliveryStatus))
            .GroupBy(delivery => delivery.DriverId)
            .Select(group => new { DriverId = group.Key, Count = group.Count() })
            .ToListAsync(ct);

        var busyCounts = busyDrivers.ToDictionary(driver => driver.DriverId, driver => driver.Count);

        var drivers = await _db.Drivers
            .AsNoTracking()
            .OrderBy(driver => driver.DriverName)
            .Select(driver => new
            {
                driver.DriverId,
                driver.DriverName,
                driver.Phone,
                driver.VehicleNumber,
            })
            .ToListAsync(ct);

        var driverOptions = drivers
            .Select(driver => new AdminDriverOptionVM
            {
                DriverId = driver.DriverId,
                DriverName = driver.DriverName,
                Phone = driver.Phone,
                VehicleNumber = driver.VehicleNumber,
                ActiveDeliveryCount = busyCounts.GetValueOrDefault(driver.DriverId),
            })
            .OrderBy(driver => !driver.IsAvailable)
            .ThenBy(driver => driver.DriverName)
            .ToList();

        var vm = new AdminOrderListVM
        {
            Orders = orders,
            OrderStatusOptions = OrderStatuses.All
                .Select(status => new AdminStatusOptionVM
                {
                    Value = status,
                    Label = OrderStatuses.GetLabel(status),
                })
                .ToList(),
            PaymentStatusOptions = PaymentStatuses.All
                .Select(status => new AdminStatusOptionVM
                {
                    Value = status,
                    Label = PaymentStatuses.GetLabel(status),
                })
                .ToList(),
            DriverOptions = driverOptions,
            Page = currentPage,
            PageSize = OrdersPageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
        };

        // The order forms refresh just the work-queue region over AJAX, so an
        // AJAX GET returns the partial instead of the whole page shell.
        return IsAjaxRequest
            ? PartialView("_Orders", vm)
            : View(vm);
    }

    // ==============
    // Order history
    // ==============
    /// <summary>
    /// Finished orders only: delivered and cancelled. The work queue hides these
    /// once they are done, so this is the read-only archive for completed orders.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> OrderHistory(
        string filter = AdminOrderHistoryFilters.All,
        int page = 1,
        CancellationToken ct = default)
    {
        var selectedFilter = AdminOrderHistoryFilters.Normalize(filter);
        var statuses = AdminOrderHistoryFilters.StatusesFor(selectedFilter);

        var historyQuery = _db.Orders
            .AsNoTracking()
            .Where(order => statuses.Contains(order.OrderStatus));

        var totalCount = await historyQuery.CountAsync(ct);
        var totalPages = (int)Math.Ceiling(totalCount / (double)OrdersPageSize);
        var currentPage = Math.Clamp(page, 1, Math.Max(1, totalPages));

        var orders = await historyQuery
            .OrderByDescending(order => order.OrderDate)
            .ThenByDescending(order => order.OrderId)
            .Skip((currentPage - 1) * OrdersPageSize)
            .Take(OrdersPageSize)
            .Select(order => new AdminOrderHistoryItemVM
            {
                OrderId = order.OrderId,
                OrderDate = order.OrderDate,
                CustomerName = order.User.Name,
                CustomerEmail = order.User.Email,
                ItemCount = order.Items.Sum(item => item.Quantity),
                TotalAmount = order.TotalAmount,
                OrderStatus = order.OrderStatus,
                PaymentMethod = order.Payments
                    .OrderByDescending(payment => payment.PaymentId)
                    .Select(payment => payment.PaymentMethod)
                    .FirstOrDefault(),
                PaymentStatus = order.Payments
                    .OrderByDescending(payment => payment.PaymentId)
                    .Select(payment => payment.PaymentStatus)
                    .FirstOrDefault(),
                PaymentDate = order.Payments
                    .OrderByDescending(payment => payment.PaymentId)
                    .Select(payment => payment.PaymentDate)
                    .FirstOrDefault(),
                DeliveryStatus = order.Delivery != null ? order.Delivery.DeliveryStatus : null,
                DriverName = order.Delivery != null ? order.Delivery.Driver.DriverName : null,
                DeliveredTime = order.Delivery != null ? order.Delivery.DeliveredTime : null,
            })
            .ToListAsync(ct);

        foreach (var order in orders)
        {
            order.OrderDate = ToKualaLumpur(order.OrderDate);

            if (order.PaymentDate is not null)
            {
                order.PaymentDate = ToKualaLumpur(order.PaymentDate.Value);
            }

            if (order.DeliveredTime is not null)
            {
                order.DeliveredTime = ToKualaLumpur(order.DeliveredTime.Value);
            }
        }

        var historyStatusCounts = await _db.Orders
            .AsNoTracking()
            .Where(order => order.OrderStatus == OrderStatuses.Delivered
                || order.OrderStatus == OrderStatuses.Cancelled)
            .GroupBy(order => order.OrderStatus)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToListAsync(ct);

        int CountForFilter(string value)
        {
            var wanted = AdminOrderHistoryFilters.StatusesFor(value);

            return historyStatusCounts
                .Where(row => wanted.Contains(row.Status, StringComparer.Ordinal))
                .Sum(row => row.Count);
        }

        var filters = AdminOrderHistoryFilters.Values
            .Select(value => new OrderFilterOptionVM
            {
                Value = value,
                Label = AdminOrderHistoryFilters.GetLabel(value),
                Count = CountForFilter(value),
                IsSelected = string.Equals(value, selectedFilter, StringComparison.Ordinal),
            })
            .ToList();

        return View(new AdminOrderHistoryVM
        {
            Orders = orders,
            Filters = filters,
            Filter = selectedFilter,
            Page = currentPage,
            PageSize = OrdersPageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
        });
    }

    /// <summary>
    /// Assigns a driver chosen by the admin to an order that is ready for
    /// pickup. Dispatch is deliberately manual; the customer pages never assign
    /// a driver on their own.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignDriver(
        int id,
        int driverId,
        int page = 1,
        CancellationToken ct = default)
    {
        var result = await _delivery.AssignDriverAsync(id, driverId, ct);

        return OrderUpdateResult(result.Succeeded, result.Message, page, id);
    }

    /// <summary>
    /// Updates an order's status and, for cash-on-delivery payments, its payment
    /// status. Confirming an order is deliberately cash-only: card orders are
    /// confirmed by Stripe once the payment succeeds, so an admin must not be able
    /// to mark an unpaid card order as confirmed.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(
        int id,
        string? orderStatus,
        string? paymentStatus,
        int page = 1,
        CancellationToken ct = default)
    {
        var order = await _db.Orders
            .Include(o => o.Payments)
            .FirstOrDefaultAsync(o => o.OrderId == id, ct);

        if (order is null)
        {
            return NotFound();
        }

        var payment = order.Payments
            .OrderByDescending(p => p.PaymentId)
            .FirstOrDefault();

        var normalizedOrderStatus = NormalizeStatus(OrderStatuses.All, orderStatus);
        if (normalizedOrderStatus is null)
        {
            return OrderUpdateResult(false, "Choose a valid order status.", page, id);
        }

        // An empty payment status means "leave the payment untouched". This keeps
        // card payments read-only in the form while still allowing order updates.
        var normalizedPaymentStatus = payment is null || string.IsNullOrWhiteSpace(paymentStatus)
            ? payment?.PaymentStatus
            : NormalizeStatus(PaymentStatuses.All, paymentStatus);

        if (payment is not null
            && !string.IsNullOrWhiteSpace(paymentStatus)
            && normalizedPaymentStatus is null)
        {
            return OrderUpdateResult(false, "Choose a valid payment status.", page, id);
        }

        var isCashPayment = payment is not null
            && string.Equals(payment.PaymentMethod, PaymentMethods.CashOnDelivery, StringComparison.Ordinal);

        if (string.Equals(normalizedOrderStatus, OrderStatuses.Confirmed, StringComparison.Ordinal)
            && !isCashPayment)
        {
            return OrderUpdateResult(
                false,
                $"Order #{id} cannot be confirmed manually. Only cash-on-delivery orders can be confirmed here; card orders are confirmed by Stripe when the payment succeeds.",
                page,
                id);
        }

        var paymentChanged = payment is not null
            && normalizedPaymentStatus is not null
            && !string.Equals(payment.PaymentStatus, normalizedPaymentStatus, StringComparison.Ordinal);

        if (paymentChanged && !isCashPayment)
        {
            return OrderUpdateResult(
                false,
                $"The payment status of order #{id} is managed by Stripe and cannot be changed here.",
                page,
                id);
        }

        var targetPaymentStatus = paymentChanged ? normalizedPaymentStatus : payment?.PaymentStatus;

        if (string.Equals(normalizedOrderStatus, OrderStatuses.Cancelled, StringComparison.Ordinal)
            && string.Equals(targetPaymentStatus, PaymentStatuses.Successful, StringComparison.Ordinal))
        {
            return OrderUpdateResult(
                false,
                $"Order #{id} has a successful payment, so it cannot be cancelled without handling the refund first.",
                page,
                id);
        }

        order.OrderStatus = normalizedOrderStatus;

        if (paymentChanged && payment is not null)
        {
            payment.PaymentStatus = normalizedPaymentStatus!;

            if (string.Equals(payment.PaymentStatus, PaymentStatuses.Successful, StringComparison.Ordinal))
            {
                payment.PaymentDate = DateTime.UtcNow;
            }
            else
            {
                payment.PaymentDate = null;
            }
        }

        // This assignment has no rider app. Marking an order out for delivery
        // therefore completes the simulated delivery immediately, so the order
        // becomes Delivered and the driver is free without anyone opening the
        // customer tracking page.
        if (string.Equals(normalizedOrderStatus, OrderStatuses.OutForDelivery, StringComparison.Ordinal))
        {
            var completion = await _delivery.CompleteDeliveryAsync(order.OrderId, null, ct);

            if (!completion.Succeeded)
            {
                return OrderUpdateResult(false, completion.Message, page, id);
            }

            return OrderUpdateResult(
                true,
                completion.Message
                    + (payment is null
                        ? string.Empty
                        : $" Payment {PaymentStatuses.GetLabel(payment.PaymentStatus)}."),
                page,
                id);
        }

        await _db.SaveChangesAsync(ct);

        return OrderUpdateResult(
            true,
            $"Order #{order.OrderId} updated to {OrderStatuses.GetLabel(order.OrderStatus)}"
                + (payment is null
                    ? "."
                    : $"; payment {PaymentStatuses.GetLabel(payment.PaymentStatus)}."),
            page,
            id);
    }

    // ==============
    // Drivers
    // ==============
    /// <summary>
    /// Lists the delivery fleet with each driver's active and completed
    /// deliveries. Availability is derived from active delivery statuses rather
    /// than a stored flag, so it always matches the dispatch screen.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Drivers(
        int page = 1,
        string? q = null,
        CancellationToken ct = default)
    {
        var search = string.IsNullOrWhiteSpace(q) ? null : q.Trim();

        if (search?.Length > 100)
        {
            search = search[..100];
        }

        var driversQuery = _db.Drivers.AsNoTracking();

        if (search is not null)
        {
            var term = search.ToLowerInvariant();

            driversQuery = driversQuery.Where(driver =>
                driver.DriverName.ToLower().Contains(term)
                || driver.Phone.ToLower().Contains(term)
                || driver.VehicleNumber.ToLower().Contains(term));
        }

        var totalCount = await driversQuery.CountAsync(ct);
        var totalPages = (int)Math.Ceiling(totalCount / (double)DriversPageSize);
        var currentPage = Math.Clamp(page, 1, Math.Max(1, totalPages));

        var drivers = await driversQuery
            .OrderBy(driver => driver.DriverName)
            .ThenBy(driver => driver.DriverId)
            .Skip((currentPage - 1) * DriversPageSize)
            .Take(DriversPageSize)
            .Select(driver => new AdminDriverItemVM
            {
                DriverId = driver.DriverId,
                DriverName = driver.DriverName,
                Phone = driver.Phone,
                VehicleNumber = driver.VehicleNumber,
                ActiveDeliveryCount = driver.Deliveries.Count(delivery =>
                    DeliveryStatuses.ActiveStatuses.Contains(delivery.DeliveryStatus)),
                CompletedDeliveryCount = driver.Deliveries.Count(delivery =>
                    delivery.DeliveryStatus == DeliveryStatuses.Delivered),
                TotalDeliveryCount = driver.Deliveries.Count,
            })
            .ToListAsync(ct);

        // Fleet-wide availability is independent of the current search, so the
        // header still answers "can I dispatch right now?" while filtering.
        var fleetCount = await _db.Drivers.CountAsync(ct);

        var busyCount = await _db.Deliveries
            .AsNoTracking()
            .Where(delivery => DeliveryStatuses.ActiveStatuses.Contains(delivery.DeliveryStatus))
            .Select(delivery => delivery.DriverId)
            .Distinct()
            .CountAsync(ct);

        return View(new AdminDriverListVM
        {
            Drivers = drivers,
            Search = search,
            Page = currentPage,
            PageSize = DriversPageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
            AvailableCount = Math.Max(0, fleetCount - busyCount),
            BusyCount = busyCount,
        });
    }

    /// <summary>Loads the add/edit form. A missing id starts a new driver.</summary>
    [HttpGet]
    public async Task<IActionResult> DriverEdit(int? id, CancellationToken ct)
    {
        if (id is not int driverId)
        {
            return View(new AdminDriverFormVM());
        }

        var driver = await _db.Drivers
            .AsNoTracking()
            .Where(item => item.DriverId == driverId)
            .Select(item => new AdminDriverFormVM
            {
                DriverId = item.DriverId,
                DriverName = item.DriverName,
                Phone = item.Phone,
                VehicleNumber = item.VehicleNumber,
                ActiveDeliveryCount = item.Deliveries.Count(delivery =>
                    DeliveryStatuses.ActiveStatuses.Contains(delivery.DeliveryStatus)),
            })
            .FirstOrDefaultAsync(ct);

        if (driver is null)
        {
            return NotFound();
        }

        return View(driver);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DriverEdit(AdminDriverFormVM vm, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return View(vm);
        }

        // Drivers are contacted by phone, so two drivers must not share one
        // number. Compare digits only so formatting differences still count as
        // the same number, and exclude the driver being edited.
        var phoneKey = NormalizePhone(vm.Phone);

        var otherDrivers = await _db.Drivers
            .AsNoTracking()
            .Where(driver => driver.DriverId != vm.DriverId)
            .Select(driver => new { driver.DriverName, driver.Phone })
            .ToListAsync(ct);

        var duplicatePhone = otherDrivers.FirstOrDefault(driver =>
            string.Equals(NormalizePhone(driver.Phone), phoneKey, StringComparison.Ordinal));

        if (duplicatePhone is not null)
        {
            ModelState.AddModelError(
                nameof(vm.Phone),
                $"This phone number is already used by {duplicatePhone.DriverName}.");

            return View(vm);
        }

        Driver driver;

        if (vm.DriverId > 0)
        {
            var existing = await _db.Drivers
                .FirstOrDefaultAsync(item => item.DriverId == vm.DriverId, ct);

            if (existing is null)
            {
                return NotFound();
            }

            driver = existing;
        }
        else
        {
            driver = new Driver();
            _db.Drivers.Add(driver);
        }

        driver.DriverName = vm.DriverName.Trim();
        driver.Phone = vm.Phone.Trim();
        driver.VehicleNumber = vm.VehicleNumber.Trim().ToUpperInvariant();

        await _db.SaveChangesAsync(ct);

        TempData["Success"] = vm.DriverId > 0
            ? $"{driver.DriverName} updated."
            : $"{driver.DriverName} added to the fleet.";

        return RedirectToAction(nameof(Drivers));
    }

    /// <summary>
    /// Deletes a driver only when no delivery references them, because
    /// DELIVERY -> DRIVER is Restrict and delivery history must be kept.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteDriver(
        int id,
        int page = 1,
        string? q = null,
        CancellationToken ct = default)
    {
        var driver = await _db.Drivers
            .FirstOrDefaultAsync(item => item.DriverId == id, ct);

        if (driver is null)
        {
            return NotFound();
        }

        var deliveryCount = await _db.Deliveries
            .CountAsync(delivery => delivery.DriverId == id, ct);

        if (deliveryCount > 0)
        {
            TempData["Error"] =
                $"{driver.DriverName} has {deliveryCount} delivery record{(deliveryCount == 1 ? string.Empty : "s")}, "
                + "so the driver cannot be deleted. Delivery history must be kept.";

            return RedirectToAction(nameof(Drivers), new { page, q });
        }

        _db.Drivers.Remove(driver);
        await _db.SaveChangesAsync(ct);

        TempData["Success"] = $"{driver.DriverName} removed from the fleet.";
        return RedirectToAction(nameof(Drivers), new { page, q });
    }

    // ==============
    // Reviews
    // ==============
    /// <summary>
    /// Lists customer reviews for moderation, newest first. Admins can filter by
    /// star rating and search the customer, product and comment text.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Reviews(
        int page = 1,
        int? rating = null,
        string? q = null,
        CancellationToken ct = default)
    {
        var selectedRating = rating is >= MinReviewRating and <= MaxReviewRating
            ? rating
            : null;

        var search = string.IsNullOrWhiteSpace(q) ? null : q.Trim();

        if (search?.Length > 100)
        {
            search = search[..100];
        }

        var reviewsQuery = _db.Reviews.AsNoTracking();

        if (selectedRating is int stars)
        {
            reviewsQuery = reviewsQuery.Where(review => review.Rating == stars);
        }

        if (search is not null)
        {
            var term = search.ToLowerInvariant();

            reviewsQuery = reviewsQuery.Where(review =>
                review.Comment.ToLower().Contains(term)
                || review.User.Name.ToLower().Contains(term)
                || review.User.Email.ToLower().Contains(term)
                || review.Product.ProductName.ToLower().Contains(term));
        }

        var totalCount = await reviewsQuery.CountAsync(ct);
        var totalPages = (int)Math.Ceiling(totalCount / (double)ReviewsPageSize);
        var currentPage = Math.Clamp(page, 1, Math.Max(1, totalPages));

        var reviews = await reviewsQuery
            .OrderByDescending(review => review.ReviewDate)
            .ThenByDescending(review => review.ReviewId)
            .Skip((currentPage - 1) * ReviewsPageSize)
            .Take(ReviewsPageSize)
            .Select(review => new AdminReviewItemVM
            {
                ReviewId = review.ReviewId,
                OrderId = review.OrderId,
                ProductId = review.ProductId,
                ProductName = review.Product.ProductName,
                CustomerName = review.User.Name,
                CustomerEmail = review.User.Email,
                Rating = review.Rating,
                Comment = review.Comment,
                ReviewDate = review.ReviewDate,
            })
            .ToListAsync(ct);

        foreach (var review in reviews)
        {
            review.ReviewDate = ToKualaLumpur(review.ReviewDate);
        }

        // Filter counts are independent of the current search/rating so the
        // toolbar always shows the full rating distribution.
        var ratingCounts = await _db.Reviews
            .AsNoTracking()
            .GroupBy(review => review.Rating)
            .Select(group => new { Rating = group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.Rating, row => row.Count, ct);

        var allCount = ratingCounts.Values.Sum();
        var averageRating = allCount == 0
            ? 0
            : ratingCounts.Sum(row => row.Key * row.Value) / (double)allCount;

        return View(new AdminReviewListVM
        {
            Reviews = reviews,
            Search = search,
            Rating = selectedRating,
            RatingCounts = ratingCounts,
            TotalCount = totalCount,
            AllCount = allCount,
            AverageRating = averageRating,
            Page = currentPage,
            PageSize = ReviewsPageSize,
            TotalPages = totalPages,
        });
    }

    /// <summary>
    /// Removes a review from the storefront and the dish page. Reviews have no
    /// dependent rows, so the row can be deleted without touching orders.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteReview(
        int id,
        int page = 1,
        int? rating = null,
        string? q = null,
        CancellationToken ct = default)
    {
        var review = await _db.Reviews
            .Include(item => item.User)
            .Include(item => item.Product)
            .FirstOrDefaultAsync(item => item.ReviewId == id, ct);

        if (review is null)
        {
            return NotFound();
        }

        _db.Reviews.Remove(review);
        await _db.SaveChangesAsync(ct);

        TempData["Success"] =
            $"{review.User.Name}'s review of {review.Product.ProductName} was deleted.";

        return RedirectToAction(nameof(Reviews), new { page, rating, q });
    }

    // ==============
    // Helpers
    // ==============
    /// <summary>True when the order page's JavaScript submitted the form.</summary>
    private bool IsAjaxRequest =>
        string.Equals(
            Request.Headers["X-Requested-With"].ToString(),
            "XMLHttpRequest",
            StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Stores the outcome for the refreshed page and answers either JSON (AJAX)
    /// or a normal redirect (progressive enhancement / JavaScript disabled).
    /// </summary>
    private IActionResult OrderUpdateResult(
        bool succeeded,
        string message,
        int page,
        int? orderId = null)
    {
        TempData[succeeded ? "Success" : "Error"] = message;

        if (IsAjaxRequest)
        {
            return Json(new { success = succeeded, message });
        }

        var ordersUrl = Url.Action(nameof(Orders), new { page })!;

        return orderId is int id
            ? Redirect($"{ordersUrl}#order-{id}")
            : Redirect(ordersUrl);
    }

    /// <summary>
    /// Maps a submitted status to its canonical stored value, ignoring case and
    /// surrounding whitespace. Returns null when the value is not allowed.
    /// </summary>
    private static string? NormalizeStatus(IReadOnlyList<string> allowed, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();

        return allowed.FirstOrDefault(status =>
            string.Equals(status, trimmed, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Digits-only form of a phone number, so "+60 12-345 6789" and
    /// "+60123456789" are treated as the same number.
    /// </summary>
    private static string NormalizePhone(string phone) =>
        string.Concat(phone.Where(char.IsDigit));

    private static DateTime ToKualaLumpur(DateTime value)
    {
        if (value.Kind == DateTimeKind.Local)
        {
            value = value.ToUniversalTime();
        }
        else if (value.Kind == DateTimeKind.Unspecified)
        {
            value = DateTime.SpecifyKind(value, DateTimeKind.Utc);
        }

        return TimeZoneInfo.ConvertTimeFromUtc(value, KualaLumpurTimeZone);
    }

    private static TimeZoneInfo ResolveKualaLumpurTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Asia/Kuala_Lumpur");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.Utc;
        }
        catch (InvalidTimeZoneException)
        {
            return TimeZoneInfo.Utc;
        }
    }
}
