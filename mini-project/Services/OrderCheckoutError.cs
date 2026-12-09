namespace mini_project.Services;

/// <summary>
/// One checkout validation failure. <paramref name="Field"/> matches a
/// <see cref="CheckoutVM"/> property so the controller can put the message back
/// on the right form field; an empty value means the form as a whole.
/// </summary>
public sealed record OrderCheckoutError(string Field, string Message);
