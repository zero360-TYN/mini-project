using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using mini_project.Models;
using mini_project.ViewModels;
using System.Security.Claims;
using System.Security.Cryptography;
using mini_project.Services;

namespace mini_project.Controllers;

    public class AccountController : Controller
{
    private readonly DB _db;
    private readonly IEmailService _emailService;
    private readonly ILogger<AccountController> _logger;

    public AccountController(
        DB db,
        IEmailService emailService,
        ILogger<AccountController> logger)
    {
        _db = db;
        _emailService = emailService;
        _logger = logger;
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

    // ==============
    // Forgot Password - GET
    // ==============
    [HttpGet]
    public IActionResult ForgotPassword()
    {
        return View();
    }

    // ==============
    // Forgot Password - POST
    // ==============
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordVM vm)
    {
        if (!ModelState.IsValid)
            return View(vm);

        string email = vm.Email.Trim();

        var user = await _db.AppUsers.FirstOrDefaultAsync(
            u => u.Email.ToLower() == email.ToLower());

        // Give the same response whether the email exists or not.
        if (user == null)
        {
            TempData["Success"] =
                "If this email is registered, an OTP will be sent.";

            return RedirectToAction("ResetPassword", new { email });
        }

        // Invalidate previous unused OTPs for this user.
        var previousOtps = await _db.PasswordResetOtps
            .Where(o => o.UserId == user.UserId && !o.IsUsed)
            .ToListAsync();

        foreach (var previousOtp in previousOtps)
        {
            previousOtp.IsUsed = true;
        }

        // Generate a random 6-digit OTP.
        string otp = RandomNumberGenerator
            .GetInt32(100000, 1000000)
            .ToString();

        var otpRecord = new PasswordResetOtp
        {
            UserId = user.UserId,
            CreatedAt = DateTime.Now,
            ExpiresAt = DateTime.Now.AddMinutes(5),
            FailedAttempts = 0,
            IsUsed = false
        };

        // Store the hashed OTP, not the original OTP.
        var otpHasher = new PasswordHasher<PasswordResetOtp>();

        otpRecord.OtpHash = otpHasher.HashPassword(otpRecord, otp);

        _db.PasswordResetOtps.Add(otpRecord);
        await _db.SaveChangesAsync();

        try
        {
            await _emailService.SendEmailAsync(
                user.Email,
                "Password Reset OTP",
                $"Your password reset OTP is: {otp}\n\n" +
                "This OTP will expire in 5 minutes. " +
                "If you did not request this, please ignore this email.");

            TempData["Success"] =
                "If this email is registered, an OTP will be sent.";

            return RedirectToAction("ResetPassword", new { email });
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to send the password reset OTP email to {Email}.",
                user.Email);

            // Invalidate the OTP if the email could not be sent.
            otpRecord.IsUsed = true;
            await _db.SaveChangesAsync();

            ModelState.AddModelError(
                "",
                "Unable to send the OTP email. Please try again.");

            return View(vm);
        }
    }

    // ==============
    // Reset Password - GET
    // ==============
    [HttpGet]
    public IActionResult ResetPassword(string? email)
    {
        var vm = new ResetPasswordVM
        {
            Email = email ?? string.Empty
        };

        return View(vm);
    }

    // ==============
    // Reset Password - POST
    // ==============
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordVM vm)
    {
        if (!ModelState.IsValid)
            return View(vm);

        string email = vm.Email.Trim();

        var user = await _db.AppUsers.FirstOrDefaultAsync(
            u => u.Email.ToLower() == email.ToLower());

        if (user == null)
        {
            ModelState.AddModelError("", "Invalid or expired OTP.");
            return View(vm);
        }

        var otpRecord = await _db.PasswordResetOtps
            .Where(o => o.UserId == user.UserId && !o.IsUsed)
            .OrderByDescending(o => o.CreatedAt)
            .FirstOrDefaultAsync();

        if (otpRecord == null ||
            otpRecord.ExpiresAt < DateTime.Now ||
            otpRecord.FailedAttempts >= 5)
        {
            ModelState.AddModelError("", "Invalid or expired OTP.");
            return View(vm);
        }

        var otpHasher = new PasswordHasher<PasswordResetOtp>();

        var otpResult = otpHasher.VerifyHashedPassword(
            otpRecord,
            otpRecord.OtpHash,
            vm.Otp);

        if (otpResult == PasswordVerificationResult.Failed)
        {
            otpRecord.FailedAttempts++;

            if (otpRecord.FailedAttempts >= 5)
                otpRecord.IsUsed = true;

            await _db.SaveChangesAsync();

            ModelState.AddModelError(
                "",
                "Invalid OTP. Please check your code and try again.");

            return View(vm);
        }

        // Update the user's password.
        var passwordHasher = new PasswordHasher<AppUser>();

        user.PasswordHash = passwordHasher.HashPassword(
            user,
            vm.NewPassword);

        // OTP can only be used once.
        otpRecord.IsUsed = true;

        // Invalidate any other unused OTPs.
        var otherOtps = await _db.PasswordResetOtps
            .Where(o => o.UserId == user.UserId &&
                        o.Id != otpRecord.Id &&
                        !o.IsUsed)
            .ToListAsync();

        foreach (var otherOtp in otherOtps)
        {
            otherOtp.IsUsed = true;
        }

        await _db.SaveChangesAsync();

        TempData["Success"] =
            "Your password has been reset successfully. Please log in.";

        return RedirectToAction("Login");
    }

    // ==============
    // Access Denied
    // ==============
    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }

}



