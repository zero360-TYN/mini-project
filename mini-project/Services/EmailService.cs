
using MailKit;
using MailKit.Security;
using MimeKit;

namespace mini_project.Services;

public class EmailService : IEmailService
{
    private readonly IConfiguration _configuration;

    public EmailService(IConfiguration configuration)
    {
        _configuration = configuration;
    }


    public async Task SendEmailAsync(
        string toEmail,
        string subject,
        string body)
    {
        var senderEmail =
            _configuration["EmailSettings:SenderEmail"];

        var senderName =
            _configuration["EmailSettings:SenderName"];

        var appPassword =
            _configuration["EmailSettings:AppPassword"];

        var smtpHost =
            _configuration["EmailSettings:Host"] ?? "smtp.gmail.com";

        var smtpPort =
            _configuration.GetValue("EmailSettings:Port", 587);

        var useStartTls =
            _configuration.GetValue("EmailSettings:UseStartTls", true);

        appPassword = appPassword?
            .Replace(" ", "")
            .Replace("-", "");

        if (string.IsNullOrWhiteSpace(senderEmail) ||
            string.IsNullOrWhiteSpace(appPassword))
        {
            throw new InvalidOperationException(
                "Email settings are missing. Set EmailSettings:SenderEmail " +
                "and EmailSettings:AppPassword in appsettings.json, user " +
                "secrets or environment variables.");
        }

        var email = new MimeMessage();

        email.From.Add(new MailboxAddress(
            senderName ?? "Mini Project",
            senderEmail));

        email.To.Add(MailboxAddress.Parse(toEmail));
        email.Subject = subject;

        email.Body = new TextPart("plain")
        {
            Text = body
        };

        using var smtp = new MailKit.Net.Smtp.SmtpClient();

        await smtp.ConnectAsync(
            smtpHost,
            smtpPort,
            useStartTls
                ? SecureSocketOptions.StartTls
                : SecureSocketOptions.SslOnConnect);

        await smtp.AuthenticateAsync(
    senderEmail,
    appPassword);

        if (!smtp.IsAuthenticated)
        {
            throw new InvalidOperationException(
                "Gmail authentication was not successful.");
        }

        await smtp.SendAsync(email);

        await smtp.DisconnectAsync(true);
    }
}
