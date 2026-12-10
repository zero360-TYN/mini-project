using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using mini_project.Models;

namespace mini_project.Data;

/// <summary>
/// Creates the single built-in administrator account during database
/// initialization. The check is idempotent: an existing account with the same
/// e-mail address is reused instead of duplicated, so normal application
/// startup can safely call <see cref="EnsureAdminAsync"/> after migrations.
/// </summary>
public static class AdminAccountInitializer
{
    public const string Email = "admin@honkai.food.local";
    public const string Password = "admin@1234";
    public const string DisplayName = "Honkai Admin";
    public const string Role = "Admin";

    /// <summary>
    /// Ensures the built-in admin exists and still has the Admin role.
    /// Returns true when the account was created by this call.
    /// </summary>
    public static async Task<bool> EnsureAdminAsync(
        DB db,
        CancellationToken cancellationToken = default)
    {
        var admin = await db.AppUsers.FirstOrDefaultAsync(
            user => user.Email.ToLower() == Email.ToLower(),
            cancellationToken);

        if (admin is not null)
        {
            // Never overwrite an existing password here: a later startup must
            // not reset credentials the account owner has already changed.
            if (admin.Role != Role)
            {
                admin.Role = Role;
                await db.SaveChangesAsync(cancellationToken);
            }

            return false;
        }

        admin = new AppUser
        {
            Name = DisplayName,
            Email = Email,
            Role = Role,
            CreatedAt = DateTime.UtcNow,
        };

        var hasher = new PasswordHasher<AppUser>();
        admin.PasswordHash = hasher.HashPassword(admin, Password);

        db.AppUsers.Add(admin);
        await db.SaveChangesAsync(cancellationToken);

        return true;
    }
}
