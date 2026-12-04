using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Nexid.Auth.Email;

/// <summary>SMTP delivery; without SMTP configuration the message (and its links) goes to the log for development.</summary>
public sealed class SmtpEmailSenderEmail(IOptions<SmtpOptionsEmail> options, ILogger<SmtpEmailSenderEmail> logger) : INexidEmailSenderEmail
{
    public async Task SendAsync(string to, string subject, string htmlBody, CancellationToken ct = default)
    {
        var smtp = options.Value;
        if (string.IsNullOrWhiteSpace(smtp.Host))
        {
            logger.LogWarning("SMTP not configured. E-mail to {To} — {Subject}\n{Body}", to, subject, htmlBody);
            return;
        }

        using var client = new SmtpClient(smtp.Host, smtp.Port) { EnableSsl = smtp.EnableSsl };
        if (!string.IsNullOrEmpty(smtp.Username)) client.Credentials = new NetworkCredential(smtp.Username, smtp.Password);
        using var message = new MailMessage(smtp.From, to, subject, htmlBody) { IsBodyHtml = true };
        await client.SendMailAsync(message, ct);
    }
}
