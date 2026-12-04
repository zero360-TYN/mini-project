using Microsoft.EntityFrameworkCore;

namespace mini_project.Models;

#nullable disable warnings
public class DB(DbContextOptions options) : DbContext(options)
{
    // DbSet
    public DbSet<SampleEntity> SampleEntities { get; set; }

    public DbSet<AppUser> AppUsers { get; set; }

    public DbSet<OtpVerification> OtpVerifications { get; set; }
    public DbSet<Address> Addresses { get; set; }
    public DbSet<Driver> Drivers { get; set; }
    public DbSet<Delivery> Deliveries { get; set; }
    public DbSet<TrackingLocation> TrackingLocations { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ADDRESS -------------------------------------------------------------
        modelBuilder.Entity<Address>(entity =>
        {
            entity.ToTable("ADDRESS");
            entity.HasKey(a => a.AddressId);

            entity.Property(a => a.AddressId).HasColumnName("address_id");
            entity.Property(a => a.UserId).HasColumnName("user_id");
            entity.Property(a => a.RecipientName).HasColumnName("recipient_name").HasMaxLength(100).IsRequired();
            entity.Property(a => a.Phone).HasColumnName("phone").HasMaxLength(20).IsRequired();
            entity.Property(a => a.AddressLine).HasColumnName("address_line").HasMaxLength(255).IsRequired();
            entity.Property(a => a.City).HasColumnName("city").HasMaxLength(100).IsRequired();
            entity.Property(a => a.Postcode).HasColumnName("postcode").HasMaxLength(10).IsRequired();
            entity.Property(a => a.State).HasColumnName("state").HasMaxLength(50).IsRequired();
            entity.Property(a => a.Latitude).HasColumnName("latitude").HasPrecision(9, 6);
            entity.Property(a => a.Longitude).HasColumnName("longitude").HasPrecision(9, 6);
            entity.Property(a => a.IsDefault).HasColumnName("is_default");

            // USER table does not exist yet: user_id is stored as a plain column.
            // Re-enable when the User entity lands:
            // entity.HasOne(a => a.User)
            //       .WithMany(u => u.Addresses)
            //       .HasForeignKey(a => a.UserId)
            //       .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(a => a.UserId).HasDatabaseName("IX_ADDRESS_user_id");
        });

        // DRIVER --------------------------------------------------------------
        modelBuilder.Entity<Driver>(entity =>
        {
            entity.ToTable("DRIVER");
            entity.HasKey(d => d.DriverId);

            entity.Property(d => d.DriverId).HasColumnName("driver_id");
            entity.Property(d => d.DriverName).HasColumnName("driver_name").HasMaxLength(100).IsRequired();
            entity.Property(d => d.Phone).HasColumnName("phone").HasMaxLength(20).IsRequired();
            entity.Property(d => d.VehicleNumber).HasColumnName("vehicle_number").HasMaxLength(20).IsRequired();
        });

        // DELIVERY ------------------------------------------------------------
        modelBuilder.Entity<Delivery>(entity =>
        {
            entity.ToTable("DELIVERY");
            entity.HasKey(d => d.DeliveryId);

            entity.Property(d => d.DeliveryId).HasColumnName("delivery_id");
            entity.Property(d => d.OrderId).HasColumnName("order_id");
            entity.Property(d => d.DriverId).HasColumnName("driver_id");
            entity.Property(d => d.DeliveryStatus).HasColumnName("delivery_status").HasMaxLength(30).IsRequired();
            entity.Property(d => d.PickupTime).HasColumnName("pickup_time");
            entity.Property(d => d.DeliveredTime).HasColumnName("delivered_time");

            // Only the driver relationship can be enforced today; ORDERS does not exist yet.
            entity.HasOne(d => d.Driver)
                  .WithMany(dr => dr.Deliveries)
                  .HasForeignKey(d => d.DriverId)
                  .OnDelete(DeleteBehavior.Restrict)
                  .HasConstraintName("FK_DELIVERY_DRIVER");

            // Re-enable when the Order entity lands:
            // entity.HasOne(d => d.Order)
            //       .WithOne(o => o.Delivery)
            //       .HasForeignKey<Delivery>(d => d.OrderId)
            //       .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(d => d.OrderId).HasDatabaseName("IX_DELIVERY_order_id");
            entity.HasIndex(d => d.DriverId).HasDatabaseName("IX_DELIVERY_driver_id");
        });

        // TRACKING_LOCATION ---------------------------------------------------
        modelBuilder.Entity<TrackingLocation>(entity =>
        {
            entity.ToTable("TRACKING_LOCATION");
            entity.HasKey(t => t.TrackingId);

            entity.Property(t => t.TrackingId).HasColumnName("tracking_id");
            entity.Property(t => t.DeliveryId).HasColumnName("delivery_id");
            entity.Property(t => t.Latitude).HasColumnName("latitude").HasPrecision(9, 6);
            entity.Property(t => t.Longitude).HasColumnName("longitude").HasPrecision(9, 6);
            entity.Property(t => t.RecordedAt).HasColumnName("recorded_at");

            // Pings are owned by the delivery: removing a delivery removes its trail.
            entity.HasOne(t => t.Delivery)
                  .WithMany(d => d.TrackingLocations)
                  .HasForeignKey(t => t.DeliveryId)
                  .OnDelete(DeleteBehavior.Cascade)
                  .HasConstraintName("FK_TRACKING_LOCATION_DELIVERY");

            // Newest-first lookups for the live map.
            entity.HasIndex(t => new { t.DeliveryId, t.RecordedAt })
                  .HasDatabaseName("IX_TRACKING_LOCATION_delivery_id_recorded_at");
        });
    }
}
