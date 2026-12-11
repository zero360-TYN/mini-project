using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using mini_project.Constants;
using mini_project.Extensions;
using mini_project.Services;
using Stripe;
using Stripe.Checkout;

namespace mini_project.Controllers;

/// <summary>
/// Card payments. Cash on delivery deliberately does not come through here: the
/// order is placed by <see cref="OrderController"/> and an admin updates its
/// status when the rider collects the cash.
/// </summary>
[Authorize]
public class PaymentController : Controller
{
    private const string StripePaidStatus = "paid";

    private readonly DB _db;
    private readonly ICheckoutService _checkout;
    private readonly IStripePaymentService _stripe;
    private readonly ILogger<PaymentController> _logger;

    public PaymentController(
        DB db,
        ICheckoutService checkout,
        IStripePaymentService stripe,
        ILogger<PaymentController> logger)
    {
        _db = db;
        _checkout = checkout;
        _stripe = stripe;
        _logger = logger;
    }

    // ==============
    // Card checkout
    // ==============
    /// <summary>
    /// The checkout page posts here when the customer chooses card. The order is
    /// placed first, then the browser is sent to Stripe's hosted payment page.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(CheckoutVM vm, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Challenge();
        }

        if (!string.Equals(vm.PaymentMethod, PaymentMethods.Card, StringComparison.Ordinal))
        {
            ModelState.AddModelError(
                nameof(vm.PaymentMethod),
                "Choose card as the payment method to pay by card.");

            return await CheckoutViewAsync(userId.Value, vm, ct);
        }

        if (!_stripe.IsConfigured)
        {
            ModelState.AddModelError(
                string.Empty,
                "Card payments are not configured yet. Please choose cash on delivery.");

            return await CheckoutViewAsync(userId.Value, vm, ct);
        }

        if (!ModelState.IsValid)
        {
            return await CheckoutViewAsync(userId.Value, vm, ct);
        }

        var result = await _checkout.PlaceOrderAsync(
            userId.Value,
            vm.AddressId,
            vm.PaymentMethod,
            ct);

        if (!result.Succeeded)
        {
            AddCheckoutErrors(result);
            return await CheckoutViewAsync(userId.Value, vm, ct);
        }

        var orderId = result.OrderId!.Value;
        var session = await TryCreateSessionAsync(orderId, result.TotalAmount, ct);

        if (session is null)
        {
            TempData["Error"] =
                $"Order #{orderId} was placed, but we could not start the card payment. Please try again from the order page.";

            return RedirectToAction(nameof(OrderController.Details), "Order", new { id = orderId });
        }

        await StoreSessionIdAsync(orderId, session.Id, ct);

        return Redirect(session.Url);
    }

    // ==============
    // Stripe return pages
    // ==============
    [HttpGet]
    public async Task<IActionResult> Success(string? session_id, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Challenge();
        }

        if (string.IsNullOrWhiteSpace(session_id) || !_stripe.IsConfigured)
        {
            TempData["Error"] = "We could not verify the card payment.";
            return RedirectToAction(nameof(OrderController.History), "Order");
        }

        try
        {
            var session = await _stripe.GetCheckoutSessionAsync(session_id, ct);
            var orderId = GetOrderId(session);

            if (orderId is null)
            {
                TempData["Error"] = "We could not match the card payment to an order.";
                return RedirectToAction(nameof(OrderController.History), "Order");
            }

            var order = await _db.Orders
                .Include(o => o.Payments)
                .FirstOrDefaultAsync(o => o.OrderId == orderId && o.UserId == userId, ct);

            if (order is null)
            {
                return NotFound();
            }

            if (!IsPaid(session))
            {
                TempData["Error"] =
                    $"Payment for order #{orderId} is not complete yet. You can try again from the order page.";

                return RedirectToAction(nameof(OrderController.Details), "Order", new { id = orderId });
            }

            await MarkPaymentSucceededAsync(order, session, ct);

            TempData["Success"] = $"Card payment received for order #{orderId}. Your order is confirmed.";

            return RedirectToAction(nameof(OrderController.Details), "Order", new { id = orderId });
        }
        catch (StripeException ex)
        {
            _logger.LogWarning(ex, "Could not verify Stripe Checkout Session {SessionId}.", session_id);

            TempData["Error"] = "We could not verify the card payment with Stripe.";
            return RedirectToAction(nameof(OrderController.History), "Order");
        }
    }

    [HttpGet]
    public async Task<IActionResult> Cancel(int orderId, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var orderExists = await _db.Orders
            .AsNoTracking()
            .AnyAsync(o => o.OrderId == orderId && o.UserId == userId, ct);

        if (!orderExists)
        {
            return NotFound();
        }

        // The order and its pending payment stay untouched, so the customer can
        // retry the card payment later from the order detail page.
        TempData["Error"] =
            $"Card payment for order #{orderId} was cancelled. Your order is still pending and you can try again.";

        return RedirectToAction(nameof(OrderController.Details), "Order", new { id = orderId });
    }

    // ==============
    // Retry a card payment
    // ==============
    /// <summary>
    /// Starts a new Stripe Checkout Session for an existing order whose card
    /// payment is still pending (for example after the customer cancelled the
    /// hosted payment page).
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Pay(int id, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var order = await _db.Orders
            .Include(o => o.Payments)
            .FirstOrDefaultAsync(o => o.OrderId == id && o.UserId == userId, ct);

        if (order is null)
        {
            return NotFound();
        }

        if (!_stripe.IsConfigured)
        {
            TempData["Error"] = "Card payments are not configured yet.";
            return RedirectToAction(nameof(OrderController.Details), "Order", new { id });
        }

        if (string.Equals(order.OrderStatus, OrderStatuses.Cancelled, StringComparison.Ordinal))
        {
            TempData["Error"] = "This order was cancelled and can no longer be paid.";
            return RedirectToAction(nameof(OrderController.Details), "Order", new { id });
        }

        if (order.Payments.Any(p => string.Equals(p.PaymentStatus, PaymentStatuses.Successful, StringComparison.Ordinal)))
        {
            TempData["Error"] = "This order has already been paid by card.";
            return RedirectToAction(nameof(OrderController.Details), "Order", new { id });
        }

        var payment = order.Payments
            .Where(p => string.Equals(p.PaymentMethod, PaymentMethods.Card, StringComparison.Ordinal))
            .OrderByDescending(p => p.PaymentId)
            .FirstOrDefault();

        if (payment is null)
        {
            TempData["Error"] = "This order has no card payment to complete.";
            return RedirectToAction(nameof(OrderController.Details), "Order", new { id });
        }

        if (string.Equals(payment.PaymentStatus, PaymentStatuses.Successful, StringComparison.Ordinal))
        {
            TempData["Error"] = "This order has already been paid by card.";
            return RedirectToAction(nameof(OrderController.Details), "Order", new { id });
        }

        var session = await TryCreateSessionAsync(id, order.TotalAmount, ct);

        if (session is null)
        {
            TempData["Error"] = "We could not start the card payment. Please try again.";
            return RedirectToAction(nameof(OrderController.Details), "Order", new { id });
        }

        payment.TransactionId = session.Id;
        await _db.SaveChangesAsync(ct);

        return Redirect(session.Url);
    }

    // ==============
    // Stripe webhook
    // ==============
    /// <summary>
    /// Optional safety net for payments completed after the browser left the
    /// success page. Enabled only when Stripe:WebhookSecret is configured.
    /// </summary>
    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> Webhook(CancellationToken ct)
    {
        if (!_stripe.IsWebhookConfigured)
        {
            return NotFound();
        }

        var signature = Request.Headers["Stripe-Signature"].ToString();
        if (string.IsNullOrWhiteSpace(signature))
        {
            return BadRequest();
        }

        Event stripeEvent;

        using (var reader = new StreamReader(Request.Body))
        {
            var json = await reader.ReadToEndAsync(ct);

            try
            {
                stripeEvent = _stripe.ConstructWebhookEvent(json, signature);
            }
            catch (StripeException ex)
            {
                _logger.LogWarning(ex, "Rejected a Stripe webhook with an invalid signature.");
                return BadRequest();
            }
        }

        var isCheckoutPaymentEvent =
            string.Equals(stripeEvent.Type, EventTypes.CheckoutSessionCompleted, StringComparison.Ordinal)
            || string.Equals(stripeEvent.Type, EventTypes.CheckoutSessionAsyncPaymentSucceeded, StringComparison.Ordinal);

        if (isCheckoutPaymentEvent
            && stripeEvent.Data.Object is Session session
            && IsPaid(session))
        {
            var orderId = GetOrderId(session);

            if (orderId is not null)
            {
                var order = await _db.Orders
                    .Include(o => o.Payments)
                    .FirstOrDefaultAsync(o => o.OrderId == orderId, ct);

                if (order is not null)
                {
                    await MarkPaymentSucceededAsync(order, session, ct);
                }
            }
        }

        return Ok();
    }

    // ==============
    // Helpers
    // ==============
    private async Task<Session?> TryCreateSessionAsync(
        int orderId,
        decimal amount,
        CancellationToken ct)
    {
        try
        {
            var successUrl = Url.Action(
                nameof(Success),
                "Payment",
                null,
                Request.Scheme)!;

            var cancelUrl = Url.Action(
                nameof(Cancel),
                "Payment",
                new { orderId },
                Request.Scheme)!;

            return await _stripe.CreateCheckoutSessionAsync(
                orderId,
                amount,
                successUrl,
                cancelUrl,
                User.FindFirstValue(ClaimTypes.Email),
                ct);
        }
        catch (StripeException ex)
        {
            _logger.LogError(ex, "Stripe could not create a Checkout Session for order {OrderId}.", orderId);
            return null;
        }
        catch (Exception ex) when (
            (ex is HttpRequestException or TaskCanceledException)
            && !ct.IsCancellationRequested)
        {
            // Timeouts and connection failures never reach Stripe, so the customer
            // should see the friendly retry message instead of a 500 page.
            _logger.LogError(ex, "Stripe could not be reached while creating a Checkout Session for order {OrderId}.", orderId);
            return null;
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(ex, "Stripe checkout is not configured correctly for order {OrderId}.", orderId);
            return null;
        }
    }

    private async Task StoreSessionIdAsync(int orderId, string sessionId, CancellationToken ct)
    {
        var payment = await _db.Payments
            .Where(p => p.OrderId == orderId
                && p.PaymentMethod == PaymentMethods.Card)
            .OrderByDescending(p => p.PaymentId)
            .FirstOrDefaultAsync(ct);

        if (payment is null)
        {
            _logger.LogWarning("Order {OrderId} has no card payment row to store the Stripe session id.", orderId);
            return;
        }

        payment.TransactionId = sessionId;
        await _db.SaveChangesAsync(ct);
    }

    private async Task MarkPaymentSucceededAsync(Order order, Session session, CancellationToken ct)
    {
        var payment = order.Payments
            .Where(p => string.Equals(p.PaymentMethod, PaymentMethods.Card, StringComparison.Ordinal))
            .OrderByDescending(p => p.PaymentId)
            .FirstOrDefault();

        if (payment is null)
        {
            _logger.LogWarning("Order {OrderId} has no card payment row to mark successful.", order.OrderId);
            return;
        }

        if (!string.Equals(payment.PaymentStatus, PaymentStatuses.Successful, StringComparison.Ordinal))
        {
            payment.PaymentStatus = PaymentStatuses.Successful;
            payment.PaymentDate = DateTime.UtcNow;
        }

        // Payment succeeded: move a still-pending order to Confirmed, but never
        // downgrade an order the kitchen has already advanced.
        if (string.Equals(order.OrderStatus, OrderStatuses.Pending, StringComparison.Ordinal))
        {
            order.OrderStatus = OrderStatuses.Confirmed;
        }

        payment.TransactionId = session.PaymentIntentId ?? session.Id;

        await _db.SaveChangesAsync(ct);
    }

    private async Task<IActionResult> CheckoutViewAsync(
        int userId,
        CheckoutVM submitted,
        CancellationToken ct)
    {
        var vm = await _checkout.BuildAsync(userId, ct);

        vm.AddressId = submitted.AddressId;

        if (PaymentMethods.IsSupported(submitted.PaymentMethod))
        {
            vm.PaymentMethod = submitted.PaymentMethod;
        }

        return View("~/Views/Order/Checkout.cshtml", vm);
    }

    private void AddCheckoutErrors(OrderCheckoutResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(error.Field, error.Message);
        }
    }

    private static int? GetOrderId(Session session)
    {
        if (session.Metadata is not null
            && session.Metadata.TryGetValue("order_id", out var orderReference)
            && int.TryParse(orderReference, NumberStyles.Integer, CultureInfo.InvariantCulture, out var metadataOrderId))
        {
            return metadataOrderId;
        }

        return int.TryParse(session.ClientReferenceId, NumberStyles.Integer, CultureInfo.InvariantCulture, out var referenceOrderId)
            ? referenceOrderId
            : null;
    }

    private static bool IsPaid(Session session) =>
        string.Equals(session.PaymentStatus, StripePaidStatus, StringComparison.Ordinal);
}
