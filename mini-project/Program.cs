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

// SQLite needs a stable, writable location for the database file and for the
// -wal/-shm sidecars it creates next to it. "Data Source=app.db" is resolved
// against the process working directory, which differs between `dotnet run`,
// Visual Studio, IIS and published output, so pin it to the content root.
var databasePath = Path.Combine(builder.Environment.ContentRootPath, "app.db");

// SQLite also creates statement journals and sort spills in the OS temp
// directory. A sandboxed shell, a locked-down service account or some CI images
// hand the process a temp directory it may not write to; the next write that
// needs a temp b-tree then fails with "SQLite Error 14: unable to open database
// file". Fall back to a folder inside the content root, which SQLite already
// proved writable for app.db.
EnsureWritableTempDirectory(builder.Environment.ContentRootPath);

builder.Services.AddDbContext<DB>(options =>
    options.UseSqlite($"Data Source={databasePath}"));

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

// Keeps SQLite's temporary files working when the process temp directory is
// unusable. The probe is the cheapest reliable check: if this process cannot
// create a file there, SQLite cannot either.
static void EnsureWritableTempDirectory(string contentRoot)
{
    try
    {
        var probePath = Path.Combine(Path.GetTempPath(), $"sqlite-temp-probe-{Guid.NewGuid():N}.tmp");
        File.WriteAllText(probePath, string.Empty);
        File.Delete(probePath);
        return;
    }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
    {
        // Fall through: use a directory this app itself can write to.
    }

    var fallbackPath = Path.Combine(contentRoot, "App_Data", "temp");
    Directory.CreateDirectory(fallbackPath);
    Environment.SetEnvironmentVariable("TMP", fallbackPath);
    Environment.SetEnvironmentVariable("TEMP", fallbackPath);
    Console.WriteLine(
        $"The OS temp directory is not writable; SQLite temporary files now use {fallbackPath}.");
}
