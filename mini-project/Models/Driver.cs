namespace mini_project.Models;

/// <summary>
/// DRIVER — a delivery driver who can be assigned to deliveries (docs/erd.png).
/// </summary>
public class Driver
{
    public int DriverId { get; set; }

    public string DriverName { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public string VehicleNumber { get; set; } = string.Empty;

    public ICollection<Delivery> Deliveries { get; set; } = new List<Delivery>();
}
