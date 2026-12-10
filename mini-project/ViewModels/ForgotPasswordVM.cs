
using System.ComponentModel.DataAnnotations;

namespace mini_project.ViewModels;

public class ForgotPasswordVM
{
    [Required(ErrorMessage = "Please enter your email.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    public string Email { get; set; } = string.Empty;
}
