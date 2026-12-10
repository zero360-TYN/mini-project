
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using mini_project.Services;

namespace mini_project.Controllers;

[Authorize(Roles = "Admin")]
public class EmailTestController : Controller
{
    private readonly IEmailService _emailService;
    private readonly IConfiguration _configuration;

    public EmailTestController(
        IEmailService emailService,
        IConfiguration configuration)
    {
        _emailService = emailService;
        _configuration = configuration;
    }

    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendTestEmail()
    {
        var senderEmail =
            _configuration["EmailSettings:SenderEmail"];

        if (string.IsNullOrWhiteSpace(senderEmail))
        {
            return BadRequest("Sender email is not configured.");
        }

        await _emailService.SendEmailAsync(
            senderEmail,
            "Gmail SMTP Test",
            "Congratulations! Your ASP.NET project can send emails using Gmail SMTP.");

        TempData["Success"] = "Test email sent successfully!";
        return RedirectToAction(nameof(Index));
    }
}
