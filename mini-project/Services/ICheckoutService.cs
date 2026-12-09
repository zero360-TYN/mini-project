namespace mini_project.Services;

/// <summary>
/// Builds the checkout page data and turns the signed-in customer's cart into an
/// order. Both cash and card checkout paths share this service so the totals,
/// stock checks and order rows are created in exactly one place.
/// </summary>
public interface ICheckoutService
{
    Task<CheckoutVM> BuildAsync(int userId, CancellationToken ct, int? preferredAddressId = null);

    Task<OrderCheckoutResult> PlaceOrderAsync(
        int userId,
        int addressId,
        string paymentMethod,
        CancellationToken ct);
}
