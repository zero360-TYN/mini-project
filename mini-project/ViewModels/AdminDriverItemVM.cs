namespace mini_project.ViewModels;

/// <summary>One driver card on the admin driver-management page.</summary>
public class AdminDriverItemVM
{
    public int DriverId { get; set; }

    public string DriverName { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public string VehicleNumber { get; set; } = string.Empty;

    /// <summary>Deliveries currently keeping this driver busy.</summary>
    public int ActiveDeliveryCount { get; set; }

    public int CompletedDeliveryCount { get; set; }

    public int TotalDeliveryCount { get; set; }

    public bool IsAvailable => ActiveDeliveryCount == 0;

    /// <summary>True once any delivery references the driver, which makes it undeletable.</summary>
    public bool HasDeliveryHistory => TotalDeliveryCount > 0;

    public string AvailabilityLabel => IsAvailable
        ? "Available"
        : $"On delivery ({ActiveDeliveryCount})";

    public string AvailabilityTone => IsAvailable ? "available" : "busy";

    /// <summary>Up to two initials for the avatar tile.</summary>
    public string Initials
    {
        get
        {
            var parts = DriverName.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            return parts.Length switch
            {
                0 => "?",
                1 => parts[0][..1].ToUpperInvariant(),
                _ => $"{parts[0][0]}{parts[^1][0]}".ToUpperInvariant(),
            };
        }
    }
}
