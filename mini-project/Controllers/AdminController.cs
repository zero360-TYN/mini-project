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
    private const int MenuPageSize = 12;
    private const int CategoriesPageSize = 12;
    private const int ReviewsPageSize = 10;
    private const int MinReviewRating = 1;
    private const int MaxReviewRating = 5;
    private const long MaxMenuImageBytes = 5 * 1024 * 1024;

    private static readonly string[] AllowedMenuImageExtensions = [".jpg", ".jpeg", ".png", ".webp", ".gif"];

    private static readonly TimeZoneInfo KualaLumpurTimeZone = ResolveKualaLumpurTimeZone();

    private readonly DB _db;
    private readonly IDeliveryService _delivery;
    private readonly IWebHostEnvironment _environment;

    public AdminController(DB db, IDeliveryService delivery, IWebHostEnvironment environment)
    {
        _db = db;
        _delivery = delivery;
        _environment = environment;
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
    // Menu management
    // ==============
    /// <summary>
    /// Lists every dish with its category, price, stock and storefront state.
    /// Hiding a dish is done through availability; deleting is only allowed
    /// while the dish has never appeared on an order, because ORDER_ITEM keeps
    /// sales history and restricts product deletion.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Menu(
        int page = 1,
        int? categoryId = null,
        string? q = null,
        CancellationToken ct = default)
    {
        var selectedCategoryId = categoryId is > 0 ? categoryId : null;
        var search = string.IsNullOrWhiteSpace(q) ? null : q.Trim();

        if (search?.Length > 100)
        {
            search = search[..100];
        }

        var productsQuery = _db.Products.AsNoTracking();

        if (selectedCategoryId is int category)
        {
            productsQuery = productsQuery.Where(product => product.CategoryId == category);
        }

        if (search is not null)
        {
            var term = search.ToLowerInvariant();

            productsQuery = productsQuery.Where(product =>
                product.ProductName.ToLower().Contains(term)
                || product.Description.ToLower().Contains(term)
                || product.Category.CategoryName.ToLower().Contains(term));
        }

        var totalCount = await productsQuery.CountAsync(ct);
        var totalPages = (int)Math.Ceiling(totalCount / (double)MenuPageSize);
        var currentPage = Math.Clamp(page, 1, Math.Max(1, totalPages));

        var items = await productsQuery
            .OrderBy(product => product.Category.CategoryName)
            .ThenBy(product => product.ProductName)
            .Skip((currentPage - 1) * MenuPageSize)
            .Take(MenuPageSize)
            .Select(product => new AdminMenuItemVM
            {
                ProductId = product.ProductId,
                ProductName = product.ProductName,
                Description = product.Description,
                Price = product.Price,
                ProductImage = product.ProductImage,
                StockQuantity = product.StockQuantity,
                LowStockThreshold = product.LowStockThreshold,
                Availability = product.Availability,
                CategoryId = product.CategoryId,
                CategoryName = product.Category.CategoryName,
                OrderedItemCount = product.OrderItems.Count,
                ReviewCount = product.Reviews.Count,
                CartItemCount = product.CartItems.Count,
            })
            .ToListAsync(ct);

        var categories = await LoadCategoryOptionsAsync(ct);

        // Headline numbers ignore the current filters so the toolbar always
        // answers "how healthy is the menu as a whole?".
        var totalDishes = await _db.Products.CountAsync(ct);
        var availableCount = await _db.Products
            .CountAsync(product => product.Availability && product.StockQuantity > 0, ct);
        var lowStockCount = await _db.Products
            .CountAsync(
                product => product.Availability
                    && product.StockQuantity > 0
                    && product.StockQuantity <= product.LowStockThreshold,
                ct);
        var soldOutCount = await _db.Products
            .CountAsync(product => !product.Availability || product.StockQuantity <= 0, ct);

        return View(new AdminMenuListVM
        {
            Items = items,
            Categories = categories,
            SelectedCategoryId = selectedCategoryId,
            Search = search,
            Page = currentPage,
            PageSize = MenuPageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
            TotalDishes = totalDishes,
            AvailableCount = availableCount,
            LowStockCount = lowStockCount,
            SoldOutCount = soldOutCount,
        });
    }

    /// <summary>Loads the add/edit form. A missing id starts a new dish.</summary>
    [HttpGet]
    public async Task<IActionResult> MenuItemEdit(int? id, CancellationToken ct)
    {
        var categories = await LoadCategoryOptionsAsync(ct);

        if (id is not int productId)
        {
            return View(new AdminMenuItemFormVM
            {
                Categories = categories,
                CategoryId = categories.FirstOrDefault()?.CategoryId ?? 0,
            });
        }

        var product = await _db.Products
            .AsNoTracking()
            .Where(item => item.ProductId == productId)
            .Select(item => new AdminMenuItemFormVM
            {
                ProductId = item.ProductId,
                ProductName = item.ProductName,
                CategoryId = item.CategoryId,
                Description = item.Description,
                Price = item.Price,
                StockQuantity = item.StockQuantity,
                LowStockThreshold = item.LowStockThreshold,
                ProductImage = item.ProductImage,
                Availability = item.Availability,
            })
            .FirstOrDefaultAsync(ct);

        if (product is null)
        {
            return NotFound();
        }

        product.Categories = categories;
        return View(product);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MenuItemEdit(AdminMenuItemFormVM vm, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            vm.Categories = await LoadCategoryOptionsAsync(ct);
            return View(vm);
        }

        var categoryExists = await _db.Categories
            .AnyAsync(category => category.CategoryId == vm.CategoryId, ct);

        if (!categoryExists)
        {
            ModelState.AddModelError(nameof(vm.CategoryId), "Choose an existing category.");
            vm.Categories = await LoadCategoryOptionsAsync(ct);
            return View(vm);
        }

        // Two dishes with the same name in one category would be confusing on
        // the menu, so reject the duplicate instead of silently accepting it.
        var nameKey = vm.ProductName.Trim().ToLowerInvariant();
        var otherNames = await _db.Products
            .AsNoTracking()
            .Where(product => product.ProductId != vm.ProductId && product.CategoryId == vm.CategoryId)
            .Select(product => product.ProductName)
            .ToListAsync(ct);

        var duplicateName = otherNames.FirstOrDefault(name =>
            string.Equals(name.Trim().ToLowerInvariant(), nameKey, StringComparison.Ordinal));

        if (duplicateName is not null)
        {
            ModelState.AddModelError(
                nameof(vm.ProductName),
                "A dish with this name already exists in the selected category.");
            vm.Categories = await LoadCategoryOptionsAsync(ct);
            return View(vm);
        }

        Product product;

        if (vm.ProductId > 0)
        {
            var existing = await _db.Products
                .FirstOrDefaultAsync(item => item.ProductId == vm.ProductId, ct);

            if (existing is null)
            {
                return NotFound();
            }

            product = existing;
        }
        else
        {
            product = new Product();
            _db.Products.Add(product);
        }

        var replacedImage = product.ProductImage;
        string? newImagePath = null;

        if (vm.ImageFile is { Length: > 0 } imageFile)
        {
            var imageError = ValidateMenuImage(imageFile, out var extension);

            if (imageError is null
                && !await HasValidMenuImageSignatureAsync(imageFile, extension, ct))
            {
                imageError = "That file does not look like a JPG, PNG, WebP or GIF image.";
            }

            if (imageError is not null)
            {
                ModelState.AddModelError(nameof(vm.ImageFile), imageError);
                vm.Categories = await LoadCategoryOptionsAsync(ct);
                return View(vm);
            }

            newImagePath = await SaveMenuImageAsync(imageFile, extension, ct);
        }

        product.ProductName = vm.ProductName.Trim();
        product.CategoryId = vm.CategoryId;
        product.Description = vm.Description.Trim();
        product.Price = vm.Price;
        product.StockQuantity = vm.StockQuantity;
        product.LowStockThreshold = vm.LowStockThreshold;
        product.ProductImage = newImagePath
            ?? (string.IsNullOrWhiteSpace(product.ProductImage) ? "logo.png" : product.ProductImage);
        product.Availability = vm.Availability;

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch
        {
            // Do not leave an orphaned upload behind when the row was not saved.
            if (newImagePath is not null)
            {
                TryDeleteManagedMenuImage(newImagePath);
            }

            throw;
        }

        if (newImagePath is not null)
        {
            TryDeleteManagedMenuImage(replacedImage);
        }

        TempData["Success"] = vm.ProductId > 0
            ? $"{product.ProductName} updated."
            : $"{product.ProductName} added to the menu.";

        return RedirectToAction(nameof(Menu));
    }

    /// <summary>
    /// Deletes a dish only when it has never been ordered, because
    /// ORDER_ITEM -> PRODUCT is Restrict and sales history must be kept. Dishes
    /// that were sold can be hidden by turning availability off instead.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteMenuItem(
        int id,
        int page = 1,
        int? categoryId = null,
        string? q = null,
        CancellationToken ct = default)
    {
        var product = await _db.Products
            .Include(item => item.OrderItems)
            .FirstOrDefaultAsync(item => item.ProductId == id, ct);

        if (product is null)
        {
            return NotFound();
        }

        if (product.OrderItems.Count > 0)
        {
            var orderCount = product.OrderItems
                .Select(item => item.OrderId)
                .Distinct()
                .Count();

            TempData["Error"] =
                $"{product.ProductName} appears on {orderCount} order{(orderCount == 1 ? string.Empty : "s")}, "
                + "so it cannot be deleted. Turn availability off to hide it from the menu instead.";

            return RedirectToAction(nameof(Menu), new { page, categoryId, q });
        }

        _db.Products.Remove(product);
        await _db.SaveChangesAsync(ct);

        TryDeleteManagedMenuImage(product.ProductImage);

        TempData["Success"] = $"{product.ProductName} was removed from the menu.";
        return RedirectToAction(nameof(Menu), new { page, categoryId, q });
    }

    // ==============
    // Category management
    // ==============
    /// <summary>
    /// Lists the menu categories with how many dishes each one holds. A
    /// category can only be deleted while no dish references it, because the
    /// storefront filter and dish form both depend on it.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Categories(
        int page = 1,
        string? q = null,
        CancellationToken ct = default)
    {
        var search = string.IsNullOrWhiteSpace(q) ? null : q.Trim();

        if (search?.Length > 100)
        {
            search = search[..100];
        }

        var categoriesQuery = _db.Categories.AsNoTracking();

        if (search is not null)
        {
            var term = search.ToLowerInvariant();

            categoriesQuery = categoriesQuery.Where(category =>
                category.CategoryName.ToLower().Contains(term)
                || category.Description.ToLower().Contains(term));
        }

        var totalCount = await categoriesQuery.CountAsync(ct);
        var totalPages = (int)Math.Ceiling(totalCount / (double)CategoriesPageSize);
        var currentPage = Math.Clamp(page, 1, Math.Max(1, totalPages));

        var categories = await categoriesQuery
            .OrderBy(category => category.CategoryName)
            .ThenBy(category => category.CategoryId)
            .Skip((currentPage - 1) * CategoriesPageSize)
            .Take(CategoriesPageSize)
            .Select(category => new AdminCategoryItemVM
            {
                CategoryId = category.CategoryId,
                CategoryName = category.CategoryName,
                Description = category.Description,
                ProductCount = category.Products.Count,
                AvailableProductCount = category.Products.Count(product =>
                    product.Availability && product.StockQuantity > 0),
            })
            .ToListAsync(ct);

        var totalCategories = await _db.Categories.CountAsync(ct);
        var emptyCategoryCount = await _db.Categories
            .CountAsync(category => !category.Products.Any(), ct);

        return View(new AdminCategoryListVM
        {
            Categories = categories,
            Search = search,
            Page = currentPage,
            PageSize = CategoriesPageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
            TotalCategories = totalCategories,
            EmptyCategoryCount = emptyCategoryCount,
        });
    }

    /// <summary>Loads the add/edit category form. A missing id starts a new category.</summary>
    [HttpGet]
    public async Task<IActionResult> CategoryEdit(int? id, CancellationToken ct)
    {
        if (id is not int categoryId)
        {
            return View(new AdminCategoryFormVM());
        }

        var category = await _db.Categories
            .AsNoTracking()
            .Where(item => item.CategoryId == categoryId)
            .Select(item => new AdminCategoryFormVM
            {
                CategoryId = item.CategoryId,
                CategoryName = item.CategoryName,
                Description = item.Description,
                ProductCount = item.Products.Count,
            })
            .FirstOrDefaultAsync(ct);

        if (category is null)
        {
            return NotFound();
        }

        return View(category);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CategoryEdit(AdminCategoryFormVM vm, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return View(vm);
        }

        // Category names drive the storefront filter, so reject a duplicate
        // regardless of casing or surrounding whitespace.
        var nameKey = vm.CategoryName.Trim().ToLowerInvariant();
        var otherNames = await _db.Categories
            .AsNoTracking()
            .Where(category => category.CategoryId != vm.CategoryId)
            .Select(category => category.CategoryName)
            .ToListAsync(ct);

        var duplicateName = otherNames.FirstOrDefault(name =>
            string.Equals(name.Trim().ToLowerInvariant(), nameKey, StringComparison.Ordinal));

        if (duplicateName is not null)
        {
            ModelState.AddModelError(
                nameof(vm.CategoryName),
                "A category with this name already exists.");
            return View(vm);
        }

        Category category;

        if (vm.CategoryId > 0)
        {
            var existing = await _db.Categories
                .FirstOrDefaultAsync(item => item.CategoryId == vm.CategoryId, ct);

            if (existing is null)
            {
                return NotFound();
            }

            category = existing;
        }
        else
        {
            category = new Category();
            _db.Categories.Add(category);
        }

        category.CategoryName = vm.CategoryName.Trim();
        category.Description = vm.Description.Trim();

        await _db.SaveChangesAsync(ct);

        TempData["Success"] = vm.CategoryId > 0
            ? $"{category.CategoryName} updated."
            : $"{category.CategoryName} added as a category.";

        return RedirectToAction(nameof(Categories));
    }

    /// <summary>
    /// Deletes an empty category. PRODUCT -> CATEGORY cascades, so a category
    /// with dishes must be emptied by moving or deleting those dishes first.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCategory(
        int id,
        int page = 1,
        string? q = null,
        CancellationToken ct = default)
    {
        var category = await _db.Categories
            .Include(item => item.Products)
            .FirstOrDefaultAsync(item => item.CategoryId == id, ct);

        if (category is null)
        {
            return NotFound();
        }

        if (category.Products.Count > 0)
        {
            TempData["Error"] =
                $"{category.CategoryName} has {category.Products.Count} "
                + $"dish{(category.Products.Count == 1 ? string.Empty : "es")}, so it cannot be deleted. "
                + "Move those dishes to another category first.";

            return RedirectToAction(nameof(Categories), new { page, q });
        }

        _db.Categories.Remove(category);
        await _db.SaveChangesAsync(ct);

        TempData["Success"] = $"{category.CategoryName} was removed.";
        return RedirectToAction(nameof(Categories), new { page, q });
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
    /// <summary>
    /// Checks the upload's extension and size. Returns an error message, or
    /// null when the file may be stored; <paramref name="extension"/> is the
    /// normalized extension used for the stored file name.
    /// </summary>
    private static string? ValidateMenuImage(IFormFile file, out string extension)
    {
        extension = Path.GetExtension(file.FileName).ToLowerInvariant();

        if (!AllowedMenuImageExtensions.Contains(extension, StringComparer.Ordinal))
        {
            return "Choose a JPG, PNG, WebP or GIF image.";
        }

        if (file.Length > MaxMenuImageBytes)
        {
            return "The image is larger than 5 MB. Choose a smaller file.";
        }

        return null;
    }

    /// <summary>
    /// Reads the first bytes of the upload to confirm it really is an image,
    /// so renaming an HTML or script file to .png cannot get it stored.
    /// </summary>
    private static async Task<bool> HasValidMenuImageSignatureAsync(
        IFormFile file,
        string extension,
        CancellationToken ct)
    {
        var header = new byte[12];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAsync(header.AsMemory(0, header.Length), ct);

        if (read < header.Length)
        {
            return false;
        }

        return extension switch
        {
            ".jpg" or ".jpeg" => header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47,
            ".gif" => header[0] == 0x47 && header[1] == 0x49 && header[2] == 0x46,
            ".webp" => header[0] == 0x52
                && header[1] == 0x49
                && header[2] == 0x46
                && header[3] == 0x46
                && header[8] == 0x57
                && header[9] == 0x45
                && header[10] == 0x42
                && header[11] == 0x50,
            _ => false,
        };
    }

    /// <summary>
    /// Stores an uploaded image under wwwroot/images/menu with a generated
    /// name and returns the path stored on the product.
    /// </summary>
    private async Task<string> SaveMenuImageAsync(
        IFormFile file,
        string extension,
        CancellationToken ct)
    {
        var folder = Path.Combine(_environment.WebRootPath, "images", "menu");
        Directory.CreateDirectory(folder);

        var fileName = $"{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(folder, fileName);

        await using var stream = new FileStream(fullPath, FileMode.CreateNew);
        await file.CopyToAsync(stream, ct);

        return $"menu/{fileName}";
    }

    /// <summary>
    /// Best-effort removal of an uploaded image. Only files in images/menu are
    /// touched, so seeded images and shared assets such as logo.png stay put.
    /// </summary>
    private void TryDeleteManagedMenuImage(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return;
        }

        var normalized = relativePath.Replace('\\', '/').TrimStart('/');

        if (!normalized.StartsWith("menu/", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var imageRoot = Path.GetFullPath(Path.Combine(_environment.WebRootPath, "images"));
        var candidate = Path.GetFullPath(Path.Combine(imageRoot, normalized));

        if (!candidate.StartsWith(
                imageRoot + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (System.IO.File.Exists(candidate))
        {
            System.IO.File.Delete(candidate);
        }
    }

    /// <summary>Category choices for the menu form and filter bar.</summary>
    private async Task<IReadOnlyList<CategoryOptionVM>> LoadCategoryOptionsAsync(CancellationToken ct)
    {
        return await _db.Categories
            .AsNoTracking()
            .OrderBy(category => category.CategoryName)
            .Select(category => new CategoryOptionVM
            {
                CategoryId = category.CategoryId,
                CategoryName = category.CategoryName,
                ProductCount = category.Products.Count,
            })
            .ToListAsync(ct);
    }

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
