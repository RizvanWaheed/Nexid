using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Auth.Contracts;
using Nexid.Auth.Email;
using Nexid.Auth.Tenancy;
using Nexid.Auth.Password.Domain;

namespace Nexid.Auth.Password.Application.Services;

/// <summary>Password e-mails, in the user's profile language, else the language the request was made in (<c>uiLocale</c>), else the tenant default.</summary>
public sealed class PasswordEmailService(VerificationTokenService tokens, INexidEmailSenderEmail email, IOptions<NexidOptions> options)
{
    public async Task SendResetAsync(UserDtoContracts user, TenantInfoTenancy tenant, CancellationToken ct, string? uiLocale = null)
    {
        if (user.Email is null) return;
        var token = await tokens.IssueAsync(user.Id, user.TenantId, TokenPurpose.PasswordReset, TimeSpan.FromHours(1), ct);
        var (subject, html) = EmailTemplatesEmail.ResetPassword(options.Value.ProductName, tenant.Name, Link("reset-password", tenant, user, token), tenant.Languages.Resolve(user.Locale, uiLocale));
        await email.SendAsync(user.Email, subject, html, ct);
    }

    public async Task SendInvitationAsync(UserDtoContracts user, TenantInfoTenancy tenant, CancellationToken ct, string? uiLocale = null)
    {
        if (user.Email is null) return;
        var token = await tokens.IssueAsync(user.Id, user.TenantId, TokenPurpose.PasswordReset, TimeSpan.FromDays(7), ct);
        var (subject, html) = EmailTemplatesEmail.Invitation(options.Value.ProductName, tenant.Name, Link("reset-password", tenant, user, token), tenant.Languages.Resolve(user.Locale, uiLocale));
        await email.SendAsync(user.Email, subject, html, ct);
    }

    public async Task SendConfirmationAsync(UserDtoContracts user, TenantInfoTenancy tenant, CancellationToken ct, string? uiLocale = null)
    {
        if (user.Email is null || user.EmailConfirmed) return;
        var token = await tokens.IssueAsync(user.Id, user.TenantId, TokenPurpose.EmailConfirmation, TimeSpan.FromHours(24), ct);
        var (subject, html) = EmailTemplatesEmail.ConfirmEmail(options.Value.ProductName, tenant.Name, Link("confirm-email", tenant, user, token), tenant.Languages.Resolve(user.Locale, uiLocale));
        await email.SendAsync(user.Email, subject, html, ct);
    }

    private string Link(string page, TenantInfoTenancy tenant, UserDtoContracts user, string token) =>
        $"{options.Value.PublicOrigin.TrimEnd('/')}/{page}?tenant={Uri.EscapeDataString(tenant.Slug)}&uid={user.Id}&token={token}";
}
