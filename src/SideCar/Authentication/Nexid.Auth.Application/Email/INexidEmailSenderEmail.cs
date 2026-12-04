namespace Nexid.Auth.Email;

public interface INexidEmailSenderEmail
{
    Task SendAsync(string to, string subject, string htmlBody, CancellationToken ct = default);
}
