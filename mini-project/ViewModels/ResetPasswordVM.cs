
using System.ComponentModel.DataAnnotations;

namespace mini_project.ViewModels;

public class ResetPasswordVM
{
    [Required(ErrorMessage = "Please enter your email.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter your OTP.")]
    [StringLength(6, MinimumLength = 6, ErrorMessage = "OTP must contain exactly 6 digits.")]
    [RegularExpression(@"^\d{6}$",ErrorMessage = "OTP must contain only numbers.")]
    public string Otp { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter your new password.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters.")]
    [DataType(DataType.Password)]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please confirm your new password.")]
    [DataType(DataType.Password)]
    [Compare(nameof(NewPassword),ErrorMessage = "Passwords do not match.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
