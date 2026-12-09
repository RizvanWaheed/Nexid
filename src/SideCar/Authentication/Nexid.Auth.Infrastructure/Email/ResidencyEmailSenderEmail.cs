using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nexid.Auth.Tenancy;

namespace Nexid.Auth.Email;

/// <summary>
/// Data residency for every e-mail Nexid sends (confirmations, password resets, invitations, codes and links): for an
/// organisation that restricts transfers, mail goes out only when the SMTP relay is declared in the region
/// (<c>Nexid:Residency:ProcessorsInRegion</c> lists <c>email</c>). Otherwise it is not sent and a warning is logged; the
/// caller's answer does not change, so a refused message reveals nothing about the account.
/// </summary>
public sealed class ResidencyEmailSenderEmail(SmtpEmailSenderEmail inner, ITenantContextTenancy tenancy, IOptions<NexidOptions> nexid,
    ILogger<ResidencyEmailSenderEmail> logger) : INexidEmailSenderEmail
{
    public Task SendAsync(string to, string subject, string htmlBody, CancellationToken ct = default)
    {
        if (tenancy.Tenant is { } tenant && !ResidencyGuardTenancy.MayUseProcessor(nexid.Value.Residency, tenant, "email"))
        {
            logger.LogWarning("E-mail for organisation {Tenant} not sent: it restricts transfers and the SMTP relay is not declared in region {Region} (Nexid:Residency:ProcessorsInRegion).",
                tenant.Slug, nexid.Value.Residency.Region);
            return Task.CompletedTask;
        }
        return inner.SendAsync(to, subject, htmlBody, ct);
    }
}
