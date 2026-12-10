using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace mini_project.Models;

/// <summary>
/// DRIVER — a delivery driver who can be assigned to deliveries (docs/erd.png).
/// </summary>
[Table("DRIVER")]
public class Driver
{
    // columns
    [Key, Column("driver_id")]
    public int DriverId { get; set; }

    [Column("driver_name"), MaxLength(100), Required]
    public string DriverName { get; set; } = string.Empty;

    [Column("phone"), MaxLength(20), Required]
    public string Phone { get; set; } = string.Empty;

    [Column("vehicle_number"), MaxLength(20), Required]
    public string VehicleNumber { get; set; } = string.Empty;

    // navigational properties
    public List<Delivery> Deliveries { get; set; } = [];
}
