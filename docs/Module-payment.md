Module: payment & bill
This module allows users to make payments for their orders based on the items in their shopping cart.
It calculates the total amount, including applicable charges, and provides a convenient checkout process.

## Implemented flow

- Checkout offers two methods: **Cash on delivery** and **Card**.
- **Cash** never touches Stripe. `OrderController` creates an immediately `Confirmed` order with a
  `Pending` cash payment; an admin updates the order status after the rider collects the money.
- **Card** is handled by `PaymentController` with Stripe Checkout:
  1. The card button on the checkout page posts to `POST /Payment/Checkout`.
  2. `ICheckoutService` creates the order (status `Pending`) and its `Pending` card payment.
  3. `IStripePaymentService` creates a hosted Stripe Checkout Session in MYR and the browser is redirected to Stripe.
  4. `GET /Payment/Success` verifies the session is paid, marks the payment `Successful`, writes the Stripe
     reference, and moves the order to `Confirmed`.
  5. `GET /Payment/Cancel` leaves the order pending so the customer can retry from the order detail page.
- `POST /Payment/Pay/{id}` starts a new Stripe session for a pending card payment (retry).
- `POST /Payment/Webhook` confirms payments if the customer closes the browser before returning to the success page.
  It is enabled only when a webhook secret is configured.

## Admin order management

- `GET /Admin/Orders` is the kitchen work queue: active orders plus delivered orders that
  still need a cash payment recorded, 15 per page, with the customer, order status, payment
  method and payment status.
- `GET /Admin/OrderHistory` is the read-only archive of finished orders (delivered and
  cancelled), 15 per page, filterable by all/delivered/cancelled with per-filter counts.
  It includes delivered cash orders whose payment is still pending so the cash record can
  be audited.
- `POST /Admin/UpdateStatus` updates the order status and, for cash on delivery, the
  payment status in one step. Marking a cash payment `Successful` also records
  `PAYMENT.payment_date`.
- Confirming an order (`Confirmed`) is **cash-only**. A card order cannot be confirmed
  manually because Stripe confirms it when the card payment succeeds.
- Card payment status is read-only for admins; it is owned by Stripe. An order with a
  successful payment cannot be cancelled without handling the refund first.
- The manage-orders page submits these forms over AJAX (`wwwroot/js/admin-orders.js`) and
  refreshes only the order work-queue region, including the active-order count. Without
  JavaScript the forms still post normally and redirect back to the order card. AJAX
  requests are recognised by the `X-Requested-With: XMLHttpRequest` header.

## Cancellation rules

- A customer may cancel only while the order is `Pending` or `Confirmed`.
- `Preparing`, `ReadyForPickup`, and `OutForDelivery` orders cannot be cancelled; neither can
  `Delivered` or already `Cancelled` orders.
- A card order that has already been paid cannot be cancelled online; it needs a refund through Stripe.

## Configuration

Set the secret key and (optionally) the webhook secret with user-secrets or environment variables:

```powershell
dotnet user-secrets set "Stripe:SecretKey" "sk_test_..." --project mini-project
dotnet user-secrets set "Stripe:WebhookSecret" "whsec_..." --project mini-project
```

`Stripe:SecretKey` is preferred; the older `StripeAPI` setting is still read as a fallback.
Never commit a real key. A publishable key (`pk_...`) is rejected: Checkout Sessions can only be
created with a secret key (`sk_...`), so a misconfigured key shows the "not configured" message
instead of failing after the order is placed. Card checkout also shows a friendly error when no
key is configured.
