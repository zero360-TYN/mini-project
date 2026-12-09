using System.Text.RegularExpressions;
using Bogus;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using mini_project.Constants;
using mini_project.Models;

namespace mini_project.Data;

/// <summary>
/// Generates reproducible fake data for every business table so local UI work
/// does not need hand-written rows. It is a development tool only and never
/// runs during normal application startup.
///
/// Usage:
///   dotnet run --project mini-project -- --seed [--reset] [--random-seed 12345]
///
/// The data is internally consistent: every order belongs to one of the seeded
/// users and their saved address, order totals equal the sum of their items,
/// deliveries exist only for eligible orders, tracking pings sit on the route
/// to the delivery address, and reviews only reference delivered orders.
/// </summary>
public static class DataSeeder
{
    public const int DefaultRandomSeed = 20261210;
    public const string DemoPassword = "Seed@12345";

    // Mirrors the roles written by AccountController/AdminController until a
    // shared UserRoles constant is introduced.
    private const string CustomerRole = "Customer";
    private const string AdminRole = "Admin";

    private const int CustomerCount = 24;
    private const int AdminCount = 2;
    private const int CartCount = 8;
    private const int OrderCount = 40;
    private const int DriverCount = 6;

    // The kitchen on Jalan Ampang, used as the start of every delivery route.
    private const decimal RestaurantLatitude = 3.159500m;
    private const decimal RestaurantLongitude = 101.721500m;

    private const string DeliveryAssigned = "Assigned";
    private const string DeliveryInTransit = "InTransit";
    private const string DeliveryDelivered = "Delivered";

    private static readonly string[] OrderStatusPool =
    [
        .. Enumerable.Repeat(OrderStatuses.Delivered, 18),
        .. Enumerable.Repeat(OrderStatuses.OutForDelivery, 5),
        .. Enumerable.Repeat(OrderStatuses.ReadyForPickup, 4),
        .. Enumerable.Repeat(OrderStatuses.Preparing, 4),
        .. Enumerable.Repeat(OrderStatuses.Confirmed, 4),
        .. Enumerable.Repeat(OrderStatuses.Pending, 2),
        .. Enumerable.Repeat(OrderStatuses.Cancelled, 3),
    ];

    private static readonly string[] KualaLumpurStreets =
    [
        "Ampang", "Bukit Bintang", "Sultan Ismail", "Tun Razak", "Pudu",
        "Cheras", "Klang Lama", "Damansara", "Ipoh", "Gombak",
        "Sentul", "Chow Kit", "Tun Perak", "Raja Laut", "Imbi",
    ];

    /// <summary>
    /// Wipes and/or fills the database. Callers must run migrations first.
    /// Returns one (table, row count) pair per seeded table.
    /// </summary>
    public static async Task<List<KeyValuePair<string, int>>> SeedAsync(
        DB db,
        bool reset,
        int randomSeed,
        CancellationToken cancellationToken = default)
    {
        // Bogus reads its randomness from this static seed, so the same
        // --random-seed repeats the names, menu and order mix. Timestamps are
        // relative to the run time and password hashes use fresh salts.
        Randomizer.Seed = new Random(randomSeed);

        var faker = new Faker("en");
        var now = DateTime.UtcNow;

        // WAL mode needs sidecar shared-memory files, and a rollback journal
        // needs a journal file next to the database. Some sandboxed/CI
        // environments deny those file handles, so seed with in-memory journaling.
        await db.Database.OpenConnectionAsync(cancellationToken);
        var originalJournalMode = await ReadJournalModeAsync(db, cancellationToken);

        try
        {
            await SetJournalModeAsync(db, "memory", cancellationToken);

            var effectiveJournalMode = await ReadJournalModeAsync(db, cancellationToken);
            if (!string.Equals(effectiveJournalMode, "memory", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"SQLite could not switch to an in-memory journal (current mode: {effectiveJournalMode}). "
                    + "Stop any running instances of the app and try again.");
            }

            await db.Database.ExecuteSqlRawAsync("PRAGMA temp_store=MEMORY;", cancellationToken);

            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

            if (reset)
            {
                await ResetAsync(db, cancellationToken);
            }
            else if (await db.AppUsers.AnyAsync(cancellationToken)
                     || await db.Categories.AnyAsync(cancellationToken)
                     || await db.Orders.AnyAsync(cancellationToken))
            {
                throw new InvalidOperationException(
                    "The database already contains data. Re-run with --reset to replace it.");
            }

            // 1. Users must be saved first: OTP_VERIFICATION has no navigation
            //    property, so it needs the generated AppUsers ids.
            var users = CreateUsers(faker, now);
            db.AppUsers.AddRange(users);
            await db.SaveChangesAsync(cancellationToken);

            var customers = users.Where(user => user.Role == CustomerRole).ToList();

            var addresses = CreateAddresses(faker, customers);
            db.Addresses.AddRange(addresses);

            var otpVerifications = CreateOtpVerifications(faker, customers, now);
            db.OtpVerifications.AddRange(otpVerifications);

            var categories = CreateMenu(faker);
            db.Categories.AddRange(categories);
            await db.SaveChangesAsync(cancellationToken);

            var products = categories.SelectMany(category => category.Products).ToList();

            var drivers = CreateDrivers(faker);
            db.Drivers.AddRange(drivers);
            await db.SaveChangesAsync(cancellationToken);

            var carts = CreateCarts(faker, customers, products, now);
            db.Carts.AddRange(carts);
            await db.SaveChangesAsync(cancellationToken);

            var addressesByUser = addresses
                .GroupBy(address => address.UserId)
                .ToDictionary(group => group.Key, group => group.ToList());

            var orders = CreateOrders(faker, customers, addressesByUser, products, drivers, now);
            db.Orders.AddRange(orders);
            await db.SaveChangesAsync(cancellationToken);

            var reviews = CreateReviews(faker, orders, now);
            db.Reviews.AddRange(reviews);
            await db.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return
            [
                new("AppUsers", users.Count),
                new("ADDRESS", addresses.Count),
                new("OTP_VERIFICATION", otpVerifications.Count),
                new("CATEGORY", categories.Count),
                new("PRODUCT", products.Count),
                new("CART", carts.Count),
                new("CART_ITEM", carts.Sum(cart => cart.Items.Count)),
                new("ORDERS", orders.Count),
                new("ORDER_ITEM", orders.Sum(order => order.Items.Count)),
                new("PAYMENT", orders.Sum(order => order.Payments.Count)),
                new("DRIVER", drivers.Count),
                new("DELIVERY", orders.Count(order => order.Delivery is not null)),
                new("TRACKING_LOCATION", orders
                    .Where(order => order.Delivery is not null)
                    .Sum(order => order.Delivery!.TrackingLocations.Count)),
                new("REVIEW", reviews.Count),
            ];
        }
        finally
        {
            await RestoreJournalModeAsync(db, originalJournalMode, cancellationToken);
        }
    }

    /// <summary>
    /// Deletes seeded business rows in dependency order. RESTRICT foreign keys
    /// mean dependents (tracking, reviews, deliveries, payments, items) must go
    /// before the orders/products/users they point at.
    /// </summary>
    private static async Task ResetAsync(DB db, CancellationToken cancellationToken)
    {
        await db.TrackingLocations.ExecuteDeleteAsync(cancellationToken);
        await db.Reviews.ExecuteDeleteAsync(cancellationToken);
        await db.Deliveries.ExecuteDeleteAsync(cancellationToken);
        await db.Payments.ExecuteDeleteAsync(cancellationToken);
        await db.OrderItems.ExecuteDeleteAsync(cancellationToken);
        await db.Orders.ExecuteDeleteAsync(cancellationToken);
        await db.CartItems.ExecuteDeleteAsync(cancellationToken);
        await db.Carts.ExecuteDeleteAsync(cancellationToken);
        await db.Addresses.ExecuteDeleteAsync(cancellationToken);
        await db.Products.ExecuteDeleteAsync(cancellationToken);
        await db.Categories.ExecuteDeleteAsync(cancellationToken);
        await db.OtpVerifications.ExecuteDeleteAsync(cancellationToken);
        await db.AppUsers.ExecuteDeleteAsync(cancellationToken);
        await db.Drivers.ExecuteDeleteAsync(cancellationToken);

        // Start generated keys from 1 again so --reset produces a clean dataset.
        await db.Database.ExecuteSqlRawAsync("DELETE FROM sqlite_sequence;", cancellationToken);
    }

    private static async Task<string> ReadJournalModeAsync(DB db, CancellationToken cancellationToken)
    {
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = "PRAGMA journal_mode;";

        return await command.ExecuteScalarAsync(cancellationToken) as string ?? "delete";
    }

    private static async Task SetJournalModeAsync(
        DB db,
        string mode,
        CancellationToken cancellationToken)
    {
        // Only modes SQLite itself reports are accepted; the value is never
        // taken from command-line input.
        if (mode is not ("delete" or "truncate" or "persist" or "memory" or "wal" or "off"))
        {
            return;
        }

        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = $"PRAGMA journal_mode={mode};";
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task RestoreJournalModeAsync(
        DB db,
        string originalJournalMode,
        CancellationToken cancellationToken)
    {
        try
        {
            await SetJournalModeAsync(db, originalJournalMode, cancellationToken);
        }
        catch (SqliteException ex)
        {
            // The rows are already committed; staying in rollback-journal mode
            // is safe, so report the cleanup failure instead of hiding the seed.
            Console.Error.WriteLine(
                $"Warning: could not restore SQLite journal mode '{originalJournalMode}': {ex.Message}");
        }
    }

    private static List<AppUser> CreateUsers(Faker faker, DateTime now)
    {
        var users = new List<AppUser>();
        var hasher = new PasswordHasher<AppUser>();

        for (var index = 0; index < CustomerCount; index++)
        {
            var name = Truncate(faker.Name.FullName(), 50);
            var user = new AppUser
            {
                Name = name,
                Email = BuildCustomerEmail(name, index),
                Role = CustomerRole,
                CreatedAt = now
                    .AddDays(-faker.Random.Int(60, 365))
                    .AddMinutes(-faker.Random.Int(0, 1440)),
            };

            // Accounts are usable for local login, e.g. to test checkout and
            // order history. Auth is cookie-based and only used in development.
            user.PasswordHash = hasher.HashPassword(user, DemoPassword);
            users.Add(user);
        }

        for (var index = 0; index < AdminCount; index++)
        {
            var isStoreAdmin = index == 0;
            var user = new AppUser
            {
                Name = isStoreAdmin ? "Store Admin" : "Kitchen Manager",
                Email = isStoreAdmin ? "admin@example.com" : "manager@example.com",
                Role = AdminRole,
                CreatedAt = now.AddDays(-faker.Random.Int(180, 400)),
            };

            user.PasswordHash = hasher.HashPassword(user, DemoPassword);
            users.Add(user);
        }

        return users;
    }

    private static List<Address> CreateAddresses(Faker faker, List<AppUser> customers)
    {
        var addresses = new List<Address>();

        foreach (var user in customers)
        {
            // A few customers keep a second saved address so the address picker
            // on the checkout page has something to choose between.
            var addressCount = faker.Random.Bool(0.25f) ? 2 : 1;

            for (var index = 0; index < addressCount; index++)
            {
                var inSelangor = faker.Random.Bool(0.2f);

                var (city, postcode) = inSelangor
                    ? (faker.PickRandom("Petaling Jaya", "Subang Jaya", "Shah Alam"),
                        faker.Random.Number(40000, 48999).ToString())
                    : ("Kuala Lumpur", faker.Random.Number(50000, 59999).ToString());

                var (latitude, longitude) = inSelangor
                    ? (faker.Random.Double(3.02, 3.12), faker.Random.Double(101.45, 101.62))
                    : (faker.Random.Double(3.08, 3.22), faker.Random.Double(101.62, 101.78));

                addresses.Add(new Address
                {
                    UserId = user.UserId,
                    User = user,
                    RecipientName = user.Name,
                    Phone = MalaysianMobile(faker),
                    AddressLine = $"No. {faker.Random.Number(1, 220)}, Jalan {faker.PickRandom(KualaLumpurStreets)}",
                    City = city,
                    Postcode = postcode,
                    State = inSelangor ? "Selangor" : "Kuala Lumpur",
                    Latitude = Math.Round((decimal)latitude, 6),
                    Longitude = Math.Round((decimal)longitude, 6),
                    IsDefault = index == 0,
                });
            }
        }

        return addresses;
    }

    private static List<OtpVerification> CreateOtpVerifications(
        Faker faker,
        List<AppUser> customers,
        DateTime now)
    {
        var verifications = new List<OtpVerification>();

        foreach (var user in faker.Random.Shuffle(customers).Take(8))
        {
            var isVerified = faker.Random.Bool(0.6f);

            verifications.Add(new OtpVerification
            {
                user_id = user.UserId,
                otp_code = faker.Random.Number(100000, 999999).ToString(),
                // Unverified rows stay live for a few more minutes; verified
                // rows expired in the past, which is what a real record looks like.
                expiry_time = isVerified
                    ? now.AddMinutes(-faker.Random.Int(5, 120))
                    : now.AddMinutes(faker.Random.Int(5, 60)),
                is_verified = isVerified,
            });
        }

        return verifications;
    }

    private static List<Category> CreateMenu(Faker faker)
    {
        var categories = new List<Category>();

        foreach (var seed in Menu)
        {
            var category = new Category
            {
                CategoryName = seed.Name,
                Description = seed.Description,
            };

            foreach (var item in seed.Items)
            {
                // Every fifth product is deliberately low on stock so the
                // low-stock and out-of-stock states can be exercised in the UI.
                var stock = faker.Random.Number(1, 5) == 1
                    ? faker.Random.Number(0, 8)
                    : faker.Random.Number(20, 120);

                category.Products.Add(new Product
                {
                    ProductName = item.Name,
                    Description = item.Description,
                    Price = item.Price,
                    StockQuantity = stock,
                    LowStockThreshold = faker.Random.Number(5, 15),
                    // Only logo.png ships with the project today.
                    ProductImage = "logo.png",
                    Availability = stock > 0 && faker.Random.Bool(0.92f),
                });
            }

            categories.Add(category);
        }

        return categories;
    }

    private static List<Driver> CreateDrivers(Faker faker)
    {
        var drivers = new List<Driver>();

        for (var index = 0; index < DriverCount; index++)
        {
            drivers.Add(new Driver
            {
                DriverName = faker.Name.FullName(),
                Phone = MalaysianMobile(faker),
                VehicleNumber = $"{faker.Random.String2(3, "ABCDEFGHJKLMNPQRSTUVWXYZ")} {faker.Random.Number(1000, 9999)}",
            });
        }

        return drivers;
    }

    private static List<Cart> CreateCarts(
        Faker faker,
        List<AppUser> customers,
        List<Product> products,
        DateTime now)
    {
        var carts = new List<Cart>();
        var owners = faker.Random.Shuffle(customers).Take(CartCount).ToList();
        var sellable = products.Where(product => product.Availability && product.StockQuantity > 0).ToList();

        foreach (var user in owners)
        {
            var createdAt = now.AddMinutes(-faker.Random.Int(10, 60 * 72));
            var updatedAt = createdAt.AddMinutes(faker.Random.Int(0, 720));

            if (updatedAt > now)
            {
                updatedAt = now;
            }

            var cart = new Cart
            {
                UserId = user.UserId,
                User = user,
                CreatedAt = createdAt,
                UpdatedAt = updatedAt,
            };

            foreach (var product in faker.Random.Shuffle(sellable).Take(faker.Random.Int(1, 4)))
            {
                // Stay inside stock so the seeded carts pass checkout validation.
                var maxQuantity = Math.Min(3, Math.Max(1, product.StockQuantity));
                var quantity = faker.Random.Int(1, maxQuantity);

                cart.Items.Add(new CartItem
                {
                    ProductId = product.ProductId,
                    Product = product,
                    Quantity = quantity,
                    Subtotal = product.Price * quantity,
                });
            }

            carts.Add(cart);
        }

        return carts;
    }

    private static List<Order> CreateOrders(
        Faker faker,
        List<AppUser> customers,
        Dictionary<int, List<Address>> addressesByUser,
        List<Product> products,
        List<Driver> drivers,
        DateTime now)
    {
        var orders = new List<Order>();

        // Shuffle the weighted pool instead of sampling with replacement so the
        // status mix is the same for every run of a given seed.
        var statuses = faker.Random.Shuffle(OrderStatusPool).ToList();

        for (var index = 0; index < OrderCount; index++)
        {
            var user = faker.PickRandom(customers);
            var address = faker.PickRandom(addressesByUser[user.UserId]);
            var status = statuses[index % statuses.Count];
            var orderDate = now.AddMinutes(-OrderAgeMinutes(faker, status));

            var order = new Order
            {
                UserId = user.UserId,
                User = user,
                AddressId = address.AddressId,
                Address = address,
                OrderDate = orderDate,
                OrderStatus = status,
            };

            var total = 0m;

            foreach (var product in faker.Random.Shuffle(products).Take(faker.Random.Int(1, 4)))
            {
                var quantity = faker.Random.Int(1, 3);
                var unitPrice = product.Price;
                var subtotal = unitPrice * quantity;
                total += subtotal;

                order.Items.Add(new OrderItem
                {
                    ProductId = product.ProductId,
                    Product = product,
                    Quantity = quantity,
                    UnitPrice = unitPrice,
                    Subtotal = subtotal,
                });
            }

            order.TotalAmount = total;
            order.Payments.Add(CreatePayment(faker, order, total));

            if (ShouldHaveDelivery(faker, status))
            {
                var delivery = CreateDelivery(faker, order, address, drivers, now);
                order.Delivery = delivery;
                delivery.Order = order;
            }

            orders.Add(order);
        }

        return orders;
    }

    private static Payment CreatePayment(Faker faker, Order order, decimal amount)
    {
        var method = faker.PickRandom<string>(PaymentMethods.All);
        var payment = new Payment
        {
            Order = order,
            PaymentMethod = method,
            Amount = amount,
        };

        switch (order.OrderStatus)
        {
            case OrderStatuses.Pending:
                payment.PaymentStatus = PaymentStatuses.Pending;
                break;

            case OrderStatuses.Cancelled:
                payment.PaymentStatus = PaymentStatuses.Cancelled;
                payment.PaymentDate = order.OrderDate.AddMinutes(faker.Random.Int(2, 20));
                break;

            default:
                payment.PaymentStatus = PaymentStatuses.Successful;
                payment.PaymentDate = order.OrderDate.AddMinutes(faker.Random.Int(2, 45));

                // Cash on delivery has no gateway reference.
                if (method != PaymentMethods.CashOnDelivery)
                {
                    payment.TransactionId = $"TXN-{faker.Random.Number(10000000, 99999999)}";
                }

                break;
        }

        return payment;
    }

    private static bool ShouldHaveDelivery(Faker faker, string orderStatus) => orderStatus switch
    {
        OrderStatuses.Delivered or OrderStatuses.OutForDelivery => true,
        OrderStatuses.ReadyForPickup => faker.Random.Bool(0.85f),
        OrderStatuses.Preparing => faker.Random.Bool(0.6f),
        _ => false,
    };

    private static Delivery CreateDelivery(
        Faker faker,
        Order order,
        Address address,
        List<Driver> drivers,
        DateTime now)
    {
        var deliveryStatus = order.OrderStatus switch
        {
            OrderStatuses.Delivered => DeliveryDelivered,
            OrderStatuses.OutForDelivery => DeliveryInTransit,
            _ => DeliveryAssigned,
        };

        DateTime? pickupTime = null;
        DateTime? deliveredTime = null;

        if (order.OrderStatus is OrderStatuses.OutForDelivery or OrderStatuses.Delivered)
        {
            pickupTime = order.OrderDate.AddMinutes(faker.Random.Int(15, 35));
        }

        if (order.OrderStatus == OrderStatuses.Delivered)
        {
            deliveredTime = pickupTime!.Value.AddMinutes(faker.Random.Int(15, 50));

            if (deliveredTime > now)
            {
                deliveredTime = now;
            }
        }

        var delivery = new Delivery
        {
            Order = order,
            Driver = faker.PickRandom(drivers),
            DeliveryStatus = deliveryStatus,
            PickupTime = pickupTime,
            DeliveredTime = deliveredTime,
        };

        // Only a moving or completed delivery has GPS pings.
        if (pickupTime is not null && deliveryStatus is DeliveryInTransit or DeliveryDelivered)
        {
            var end = deliveredTime ?? now;
            var pointCount = faker.Random.Int(6, 10);

            for (var point = 0; point < pointCount; point++)
            {
                var progress = pointCount == 1 ? 1d : (double)point / (pointCount - 1);
                var recordedAt = pickupTime.Value
                    + TimeSpan.FromTicks((long)((end - pickupTime.Value).Ticks * progress));

                delivery.TrackingLocations.Add(new TrackingLocation
                {
                    Latitude = Interpolate(RestaurantLatitude, address.Latitude, progress, faker),
                    Longitude = Interpolate(RestaurantLongitude, address.Longitude, progress, faker),
                    RecordedAt = recordedAt,
                });
            }
        }

        return delivery;
    }

    private static List<Review> CreateReviews(Faker faker, List<Order> orders, DateTime now)
    {
        var reviews = new List<Review>();

        var deliveredOrders = orders.Where(order =>
            order.OrderStatus == OrderStatuses.Delivered
            && order.Delivery?.DeliveredTime is not null);

        foreach (var order in deliveredOrders)
        {
            if (!faker.Random.Bool(0.6f))
            {
                continue;
            }

            var deliveredAt = order.Delivery!.DeliveredTime!.Value;

            // One or two distinct products from the order, so a user cannot
            // post the same review twice for the same order/product pair.
            foreach (var item in faker.Random.Shuffle(order.Items).Take(faker.Random.Int(1, 2)))
            {
                var rating = WeightedRating(faker);
                var reviewDate = deliveredAt.AddMinutes(faker.Random.Int(60, 60 * 24 * 3));

                if (reviewDate > now)
                {
                    reviewDate = now.AddMinutes(-faker.Random.Int(5, 60));
                }

                reviews.Add(new Review
                {
                    UserId = order.UserId,
                    User = order.User,
                    ProductId = item.ProductId,
                    Product = item.Product,
                    OrderId = order.OrderId,
                    Order = order,
                    Rating = rating,
                    Comment = BuildReviewComment(faker, rating, item.Product.ProductName),
                    ReviewDate = reviewDate,
                });
            }
        }

        return reviews;
    }

    private static int WeightedRating(Faker faker) => faker.Random.Number(1, 100) switch
    {
        <= 55 => 5,
        <= 85 => 4,
        <= 93 => 3,
        <= 98 => 2,
        _ => 1,
    };

    private static string BuildReviewComment(Faker faker, int rating, string productName) => rating switch
    {
        5 => faker.PickRandom(new[]
        {
            $"The {productName} arrived hot and well packed. Will order again!",
            $"Best {productName} I have had in KL. Delivery was quick too.",
            $"Portion was generous and the {productName} tasted fresh.",
            $"Loved the {productName}. Everything was still warm when it reached me.",
        }),
        4 => faker.PickRandom(new[]
        {
            $"Solid {productName}; portion was generous and delivery was on time.",
            $"The {productName} was tasty. Would have liked a little more sauce.",
            $"Good value for the {productName}. I would order it again.",
        }),
        3 => faker.PickRandom(new[]
        {
            $"The {productName} was okay, though it could have been hotter.",
            $"Average {productName}. The delivery took longer than expected.",
            $"The {productName} was fine, but the portion felt small for the price.",
        }),
        2 => faker.PickRandom(new[]
        {
            $"The {productName} arrived late and was only lukewarm.",
            $"Not the best {productName} I have had. Packing could be better.",
        }),
        _ => faker.PickRandom(new[]
        {
            $"Disappointed with the {productName}; the order missed the mark.",
            $"The {productName} did not match the description. Not ordering again.",
        }),
    };

    private static int OrderAgeMinutes(Faker faker, string status) => status switch
    {
        // Active orders are recent; finished orders spread over the last 45 days.
        OrderStatuses.Pending => faker.Random.Int(2, 25),
        OrderStatuses.Confirmed => faker.Random.Int(10, 50),
        OrderStatuses.Preparing => faker.Random.Int(20, 80),
        OrderStatuses.ReadyForPickup => faker.Random.Int(35, 100),
        OrderStatuses.OutForDelivery => faker.Random.Int(70, 140),
        OrderStatuses.Delivered => faker.Random.Int(60 * 48, 60 * 24 * 45),
        OrderStatuses.Cancelled => faker.Random.Int(60 * 6, 60 * 24 * 10),
        _ => 60,
    };

    private static decimal Interpolate(decimal start, decimal end, double progress, Faker faker)
    {
        var value = start + (end - start) * (decimal)progress
            + (decimal)faker.Random.Double(-0.0007, 0.0007);

        return Math.Round(value, 6);
    }

    private static string MalaysianMobile(Faker faker)
    {
        var prefix = faker.PickRandom("10", "11", "12", "13", "16", "17", "19");
        var first = faker.Random.Number(100, 999);
        var second = faker.Random.Number(1000, 9999);

        return $"+60 {prefix}-{first} {second}";
    }

    private static string BuildCustomerEmail(string name, int index)
    {
        var slug = Regex.Replace(name.ToLowerInvariant(), "[^a-z0-9]+", ".")
            .Trim('.');

        if (slug.Length == 0)
        {
            slug = "customer";
        }

        if (slug.Length > 24)
        {
            slug = slug[..24].TrimEnd('.');
        }

        return $"{slug}.{index:D2}@example.com";
    }

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];

    private sealed record CategorySeed(string Name, string Description, MenuItemSeed[] Items);

    private sealed record MenuItemSeed(string Name, string Description, decimal Price);

    /// <summary>
    /// Curated food names keep the seeded menu believable; Bogus supplies the
    /// people, contact details, quantities, dates, prices and ratings around it.
    /// </summary>
    private static readonly CategorySeed[] Menu =
    [
        new("Rice Bowls", "Coconut rice, claypot rice and wok-fried rice bowls.", [
            new("Nasi Lemak Ayam Goreng", "Coconut rice with crispy fried chicken, sambal, anchovies and peanuts.", 12.90m),
            new("Nasi Lemak Sambal Sotong", "Coconut rice with squid in sambal, anchovies, peanuts and egg.", 14.90m),
            new("Claypot Chicken Rice", "Soy-marinated chicken and Chinese sausage over smoky claypot rice.", 13.50m),
            new("Beef Rendang Rice", "Slow-cooked beef rendang with coconut rice and pickled vegetables.", 15.90m),
            new("Nasi Goreng Kampung", "Village-style fried rice with anchovies, kangkung and a fried egg.", 10.90m),
            new("Hainanese Chicken Rice", "Poached chicken, fragrant rice, chilli sauce and ginger paste.", 11.90m),
            new("Curry Chicken Rice", "Chicken simmered in coconut curry, served with rice and potatoes.", 12.50m),
        ]),
        new("Noodles", "Wok-fried, soup and curry noodles from the hawker stall.", [
            new("Char Kway Teow", "Smoky flat rice noodles with prawns, cockles, egg and chives.", 11.50m),
            new("Hokkien Mee", "Thick yellow noodles braised in dark soy with pork and prawns.", 12.00m),
            new("Wan Tan Mee", "Springy egg noodles with char siu and pork wontons.", 9.50m),
            new("Beef Hor Fun", "Silky rice noodles with beef slices in a savoury egg gravy.", 13.00m),
            new("Curry Laksa", "Rice noodles in coconut curry broth with tofu puffs and chicken.", 12.90m),
            new("Prawn Mee", "Prawn and pork broth with yellow noodles, prawns and egg.", 13.50m),
            new("Maggi Goreng", "Fried instant noodles with egg, vegetables and sweet soy.", 9.90m),
        ]),
        new("Soup & Steamboat", "Comforting soups and sharing pots for rainy evenings.", [
            new("Bak Kut Teh", "Pork ribs in a peppery herbal broth with tofu puffs and rice.", 18.90m),
            new("Fish Head Curry", "Snapper head in tangy tamarind curry with okra and brinjal.", 24.90m),
            new("Tom Yum Seafood", "Spicy tom yum broth with prawns, squid and mushrooms.", 16.90m),
            new("Chicken Herbal Soup", "Double-boiled chicken soup with wolfberry and dang gui.", 12.90m),
            new("Steamboat Set for Two", "Assorted meat, seafood and vegetables with a simmering broth.", 28.90m),
        ]),
        new("Satay & Grill", "Charcoal-grilled skewers and plates with peanut sauce.", [
            new("Chicken Satay (10 sticks)", "Charcoal-grilled chicken skewers with peanut sauce and cucumber.", 12.90m),
            new("Beef Satay (10 sticks)", "Marinated beef skewers with peanut sauce and ketupat.", 15.90m),
            new("Grilled Chicken Wings", "Sticky honey-soy wings grilled over charcoal.", 9.90m),
            new("Sambal Stingray", "Grilled stingray topped with spicy sambal and lime.", 19.90m),
            new("Grilled Lamb Chop", "Herb-marinated lamb chop with black pepper sauce.", 26.90m),
        ]),
        new("Snacks", "Small bites to share while you wait.", [
            new("Roti Canai", "Flaky flatbread with dal curry and sambal.", 2.50m),
            new("Curry Puff", "Crisp pastry filled with curried potato and chicken.", 3.00m),
            new("Popiah", "Fresh spring roll with jicama, egg and sweet sauce.", 4.50m),
            new("Chicken Karaage", "Japanese-style crispy chicken bites with mayo.", 8.90m),
            new("French Fries", "Golden fries with chilli sauce and mayonnaise.", 6.90m),
            new("Keropok Lekor", "Fried fish sausage with sweet chilli dip.", 5.50m),
        ]),
        new("Desserts", "Local favourites to cool down after a spicy meal.", [
            new("Cendol", "Shaved ice with pandan jelly, red beans and gula melaka.", 5.90m),
            new("Ice Kacang", "Shaved ice mountain with syrups, corn, jelly and peanuts.", 6.50m),
            new("Mango Sticky Rice", "Sweet mango with coconut sticky rice and sesame.", 8.90m),
            new("Pandan Cake Slice", "Soft pandan chiffon cake with coconut cream.", 6.90m),
            new("Bubur Cha Cha", "Warm coconut dessert with yam, sweet potato and tapioca.", 5.50m),
        ]),
        new("Drinks", "Teh tarik, kopi and fresh local juices.", [
            new("Teh Tarik", "Pulled milk tea, hot or iced.", 3.50m),
            new("Kopi O", "Strong black coffee with a hint of sugar.", 3.00m),
            new("Milo Ais", "Iced chocolate malt drink.", 4.50m),
            new("Fresh Lime Juice", "Freshly squeezed lime juice with soda.", 4.90m),
            new("Sirap Bandung", "Rose syrup with evaporated milk and ice.", 4.50m),
            new("Coconut Shake", "Blended coconut flesh with milk and ice.", 6.90m),
        ]),
    ];
}
