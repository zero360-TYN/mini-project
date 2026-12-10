using System.ComponentModel.DataAnnotations;

namespace mini_project.ViewModels;

/// <summary>Create/edit form for one delivery driver.</summary>
public class AdminDriverFormVM
{
    public int DriverId { get; set; }

    [Required(ErrorMessage = "Enter the driver's name.")]
    [StringLength(100)]
    [Display(Name = "Driver name")]
    public string DriverName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a contact number.")]
    [StringLength(20)]
    [Phone(ErrorMessage = "Enter a valid phone number.")]
    [Display(Name = "Phone number")]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the vehicle number.")]
    [StringLength(20)]
    [RegularExpression(
        @"^[A-Za-z0-9 -]+$",
        ErrorMessage = "Use only letters, digits, spaces and hyphens.")]
    [Display(Name = "Vehicle number")]
    public string VehicleNumber { get; set; } = string.Empty;

    /// <summary>Shown on the edit form so an admin knows the driver is currently out.</summary>
    public int ActiveDeliveryCount { get; set; }

    public bool IsNew => DriverId == 0;

    public bool IsBusy => ActiveDeliveryCount > 0;
}
