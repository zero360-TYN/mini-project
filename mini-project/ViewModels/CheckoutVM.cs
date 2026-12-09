using System.ComponentModel.DataAnnotations;

namespace mini_project.ViewModels;

/// <summary>
/// Checkout page: the cart being bought, the addresses and payment methods the
/// customer can pick from, and the two selections they submit.
/// </summary>
public class CheckoutVM
{
    public IReadOnlyList<CheckoutItemVM> Items { get; set; } = [];

    public IReadOnlyList<AddressOptionVM> Addresses { get; set; } = [];

    public IReadOnlyList<PaymentMethodOptionVM> PaymentMethods { get; set; } = [];

    /// <summary>Server-calculated cart total; never bound from the form.</summary>
    public decimal TotalAmount { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Please choose a delivery address.")]
    public int AddressId { get; set; }

    [Required(ErrorMessage = "Please choose a payment method.")]
    [StringLength(50)]
    public string PaymentMethod { get; set; } = string.Empty;
}
