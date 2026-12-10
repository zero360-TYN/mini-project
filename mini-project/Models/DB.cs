using Microsoft.EntityFrameworkCore;

namespace mini_project.Models;

#nullable disable warnings
public class DB(DbContextOptions options) : DbContext(options)
{
    // DbSet
    public DbSet<SampleEntity> SampleEntities { get; set; }

    public DbSet<AppUser> AppUsers { get; set; }

    public DbSet<OtpVerification> OtpVerifications { get; set; }

    public DbSet<PasswordResetOtp> PasswordResetOtps { get; set; }

    public DbSet<Category> Categories { get; set; }
    public DbSet<Product> Products { get; set; }
    public DbSet<Cart> Carts { get; set; }
    public DbSet<CartItem> CartItems { get; set; }
    public DbSet<Address> Addresses { get; set; }
    public DbSet<Order> Orders { get; set; }
    public DbSet<OrderItem> OrderItems { get; set; }
    public DbSet<Payment> Payments { get; set; }
    public DbSet<Review> Reviews { get; set; }
    public DbSet<Driver> Drivers { get; set; }
    public DbSet<Delivery> Deliveries { get; set; }
    public DbSet<TrackingLocation> TrackingLocations { get; set; }

    // Table/column names, keys, relationships, delete behavior and indexes live on
    // the entities themselves (data annotations + navigation properties).
}
