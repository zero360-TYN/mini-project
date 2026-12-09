namespace mini_project.ViewModels;

/// <summary>One selectable payment method on the checkout page.</summary>
public class PaymentMethodOptionVM
{
    public string Value { get; set; } = string.Empty;

    public string Label { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;
}
