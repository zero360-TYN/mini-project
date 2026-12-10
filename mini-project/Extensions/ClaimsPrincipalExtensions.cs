using System.Security.Claims;
using System.Security.Principal;

namespace mini_project.Extensions;

public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// Reads the AppUsers id that AccountController stores in
    /// <see cref="ClaimTypes.NameIdentifier"/> at login. Accepts
    /// <see cref="IPrincipal"/> so controllers, views and view components can
    /// all use it.
    /// </summary>
    public static int? GetUserId(this IPrincipal principal)
    {
        if (principal is not ClaimsPrincipal claimsPrincipal)
        {
            return null;
        }

        var value = claimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(value, out var userId) ? userId : null;
    }
}
