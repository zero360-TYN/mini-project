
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

        appPassword = appPassword?
            .Replace(" ", "")
            .Replace("-", "");

        if (string.IsNullOrWhiteSpace(senderEmail) ||
            string.IsNullOrWhiteSpace(appPassword))
        {
            throw new InvalidOperationException(
                "Email settings are missing.");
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
            "smtp.gmail.com",
            465,
            SecureSocketOptions.SslOnConnect);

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
