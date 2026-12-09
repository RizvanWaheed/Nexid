using Microsoft.Extensions.Options;
using Nexid.Auth.Contracts;
using Nexid.Auth.Email;
using Nexid.Auth.Otp.Application.Abstractions;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Tenancy;

namespace Nexid.Auth.Otp.Application.Services;

/// <summary>
/// Sends codes and links in the user's language. Organisations that restrict data transfers (data residency) only use
/// processors declared in this region (<c>Nexid:Residency:ProcessorsInRegion</c>).
/// </summary>
public sealed class OtpDeliveryService(INexidEmailSenderEmail email, ISmsSenderAbstractions sms, IOptions<NexidOptions> nexid)
{
    public bool EmailAvailable(TenantInfoTenancy tenant) => ResidencyGuardTenancy.MayUseProcessor(nexid.Value.Residency, tenant, "email");

    public bool SmsAvailable(TenantInfoTenancy tenant) => sms.Enabled && ResidencyGuardTenancy.MayUseProcessor(nexid.Value.Residency, tenant, "sms");

    public async Task SendCodeEmailAsync(UserDtoContracts user, TenantInfoTenancy tenant, string code, string? uiLocale, CancellationToken ct)
    {
        if (!EmailAvailable(tenant)) throw new TransferRestrictedExceptionDomain("E-mail codes are not available for this organisation.");
        var (subject, html) = EmailTemplatesEmail.Code(nexid.Value.ProductName, tenant.Name, code, tenant.Languages.Resolve(user.Locale, uiLocale));
        await email.SendAsync(user.Email!, subject, html, ct);
    }

    public async Task SendMagicLinkAsync(UserDtoContracts user, TenantInfoTenancy tenant, string token, string? uiLocale, CancellationToken ct)
    {
        if (!EmailAvailable(tenant)) throw new TransferRestrictedExceptionDomain("Sign-in links are not available for this organisation.");
        var link = $"{nexid.Value.PublicOrigin.TrimEnd('/')}/login/link?tenant={Uri.EscapeDataString(tenant.Slug)}&token={Uri.EscapeDataString(token)}";
        var (subject, html) = EmailTemplatesEmail.MagicLink(nexid.Value.ProductName, tenant.Name, link, tenant.Languages.Resolve(user.Locale, uiLocale));
        await email.SendAsync(user.Email!, subject, html, ct);
    }

    /// <summary>CIBA: an application asks for the user's approval; the link opens My Account › Agent approvals.</summary>
    public async Task SendApprovalEmailAsync(UserDtoContracts user, TenantInfoTenancy tenant, string client, string? bindingMessage, string link, CancellationToken ct)
    {
        if (!EmailAvailable(tenant)) throw new TransferRestrictedExceptionDomain("E-mail is not available for this organisation.");
        var (subject, html) = EmailTemplatesEmail.Approval(nexid.Value.ProductName, tenant.Name, client, bindingMessage, link, tenant.Languages.Resolve(user.Locale));
        await email.SendAsync(user.Email!, subject, html, ct);
    }

    public async Task SendApprovalSmsAsync(string e164, TenantInfoTenancy tenant, string client, string link, string? locale, CancellationToken ct)
    {
        if (!SmsAvailable(tenant)) throw new TransferRestrictedExceptionDomain("SMS is not available for this organisation.");
        await sms.SendAsync(e164, EmailTemplatesEmail.SmsApproval(tenant.Name, client, link, tenant.Languages.Resolve(locale)), tenant.Slug, ct);
    }

    public async Task SendSmsCodeAsync(string e164, TenantInfoTenancy tenant, string code, string? locale, CancellationToken ct)
    {
        if (!SmsAvailable(tenant)) throw new TransferRestrictedExceptionDomain("SMS codes are not available for this organisation.");
        await sms.SendAsync(e164, EmailTemplatesEmail.SmsCode(tenant.Name, code, tenant.Languages.Resolve(locale)), tenant.Slug, ct);
    }
}
