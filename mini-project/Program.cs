//global using
global using mini_project.Models;
global using mini_project.ViewModels;

using Microsoft.EntityFrameworkCore;
using mini_project.Data;
using mini_project.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddConsole();

var seedMode = args.Contains("--seed", StringComparer.OrdinalIgnoreCase);
if (seedMode)
{
    // Keep the seeding summary readable instead of printing every INSERT.
    builder.Logging.AddFilter("Microsoft.EntityFrameworkCore.Database.Command", LogLevel.Warning);
}

builder.Services.AddControllersWithViews();
builder.Services.AddScoped<mini_project.Services.IEmailService,mini_project.Services.EmailService>();
builder.Services.AddAuthentication("MyCookieAuth").AddCookie("MyCookieAuth", options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    options.SlidingExpiration = true;
});
builder.Services.AddDbContext<DB>(options =>
    options.UseSqlite("Data Source=app.db"));

builder.Services.AddScoped<ICheckoutService, CheckoutService>();
builder.Services.AddScoped<IDeliveryService, DeliveryService>();
builder.Services.AddScoped<IStripePaymentService, StripePaymentService>();

var app = builder.Build();

// Development-only data seeder. It runs only when the flag is passed so the
// web app can start without silently inserting business data.
if (seedMode)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<DB>();

    var reset = args.Contains("--reset", StringComparer.OrdinalIgnoreCase);
    var randomSeed = ReadIntOption(args, "--random-seed") ?? DataSeeder.DefaultRandomSeed;

    await db.Database.MigrateAsync();

    try
    {
        var counts = await DataSeeder.SeedAsync(db, reset, randomSeed);

        // The seeder already writes this account. Call the initializer anyway so
        // the built-in admin definition lives in one place.
        await AdminAccountInitializer.EnsureAdminAsync(db);

        Console.WriteLine($"Seeded fake data into the local database (random seed {randomSeed}).");
        foreach (var (table, rows) in counts)
        {
            Console.WriteLine($"  {table,-20} {rows,5}");
        }

        // Customers are inserted before the admin account, so the first user is
        // always a usable demo customer.
        var demoCustomerEmail = await db.AppUsers
            .AsNoTracking()
            .OrderBy(user => user.UserId)
            .Select(user => user.Email)
            .FirstOrDefaultAsync();

        Console.WriteLine();
        Console.WriteLine($"Demo customer: {demoCustomerEmail ?? "(none)"}");
        Console.WriteLine($"Demo customer password: {DataSeeder.DemoPassword}");
        Console.WriteLine($"Admin account: {AdminAccountInitializer.Email}");
        Console.WriteLine($"Admin password: {AdminAccountInitializer.Password}");
    }
    catch (InvalidOperationException ex)
    {
        Console.WriteLine(ex.Message);
        Environment.ExitCode = 1;
    }

    return;
}

// Apply pending EF Core migrations on startup. Without this, tables added by
// later migrations (for example PasswordResetOtps) never reach app.db unless
// the seeder happens to be run, which breaks features such as password reset.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<DB>();
    await db.Database.MigrateAsync();

    // Make sure the built-in administrator exists after every database
    // initialization. This is development data, but it is required for the
    // /Admin pages and the README credentials to work on a fresh checkout.
    if (await AdminAccountInitializer.EnsureAdminAsync(db))
    {
        Console.WriteLine($"Created admin account: {AdminAccountInitializer.Email}");
    }
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapDefaultControllerRoute();
app.Run();

static int? ReadIntOption(string[] args, string option)
{
    var index = Array.FindIndex(args, arg => string.Equals(arg, option, StringComparison.OrdinalIgnoreCase));

    return index >= 0 && index + 1 < args.Length && int.TryParse(args[index + 1], out var value)
        ? value
        : null;
}
