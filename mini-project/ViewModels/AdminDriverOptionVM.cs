namespace mini_project.ViewModels;

/// <summary>One driver option in the admin dispatch dropdown.</summary>
public class AdminDriverOptionVM
{
    public int DriverId { get; set; }

    public string DriverName { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public string VehicleNumber { get; set; } = string.Empty;

    /// <summary>Deliveries currently keeping this driver busy.</summary>
    public int ActiveDeliveryCount { get; set; }

    public bool IsAvailable => ActiveDeliveryCount == 0;

    public string Label => IsAvailable
        ? $"{DriverName} · {VehicleNumber}"
        : $"{DriverName} · busy ({ActiveDeliveryCount})";
}
