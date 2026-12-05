using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using mini_project.Models;
using mini_project.ViewModels;
using System.Security.Claims;

namespace mini_project.Controllers;

    public class AccountController : Controller
{
    private readonly DB _db;
    public AccountController(DB db)
    {
        _db = db;
    }

    // ==============
    // Register
    // ==============
    [HttpGet]
    public IActionResult Register()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterVM vm)
    {
        if (!ModelState.IsValid)
        {
            return View(vm);
        }

        string email = vm.Email.Trim();

        bool emailExists = await _db.AppUsers.AnyAsync(u => u.Email.ToLower() == email.ToLower());

        if (emailExists)
        {
            ModelState.AddModelError(
                "Email",
                "This email address is already registered."
                );
            return View(vm);
        }

        var user = new AppUser
        {
            Name = vm.Name.Trim(),
            Email = email,
            Role = "Customer",
            CreatedAt = DateTime.Now

        };

        var hasher = new PasswordHasher<AppUser>();

        user.PasswordHash = hasher.HashPassword(user,vm.Password);

        _db.AppUsers.Add(user);

        await _db.SaveChangesAsync();

        TempData["Success"] = "Registration successful Please log in.";

        return RedirectToAction("Login");

    }

    //=========
    //Login
    //=========
    [HttpGet]
    public IActionResult Login()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginVM vm)
    {
        if (!ModelState.IsValid)
        {
            return View(vm);
        }

        string email = vm.Email.Trim();

        var user = await _db.AppUsers.FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower());

        if (user == null)
        {
            ModelState.AddModelError(
                "",
                "Invalid email or password."
                );

            return View(vm);
        }

        var hasher = new PasswordHasher<AppUser>();

        var result = hasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            vm.Password
            );

        if (result == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(
                "",
                "Invalid email or password."
                );
            return View(vm);
        }

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new Claim(ClaimTypes.Name, user.Name),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role)
            
        };

        var claimsIdentity = new ClaimsIdentity(
            claims,
            "MyCookieAuth"
            );

        var claimsPrincipal = new ClaimsPrincipal(claimsIdentity);

        var authProperties = new AuthenticationProperties
        {
            IsPersistent = vm.RememberMe
        };

        await HttpContext.SignInAsync(
            "MyCookieAuth",
            claimsPrincipal,
            authProperties
            );

        TempData["Success"] = "Login successful";

        return RedirectToAction("Index","Home");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync("MyCookieAuth");

        TempData["Success"] = "You have successfully logged out.";

        return RedirectToAction("Login");
    }


    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }

}



