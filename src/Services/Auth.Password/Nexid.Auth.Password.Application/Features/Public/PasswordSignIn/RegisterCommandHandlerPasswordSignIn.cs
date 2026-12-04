using Nexid.Auth.Password.Application.Contracts;
using Nexid.Auth.Password.Application.Services;
using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;
using Nexid.Auth.SharedKernel;

namespace Nexid.Auth.Password.Application.Features.Public.PasswordSignIn;

/// <summary>Handles <see cref="RegisterCommandPasswordSignIn"/> (POST <c>/api/auth/password/register</c>: Self-register an account).</summary>
public sealed class RegisterCommandHandlerPasswordSignIn(ITenantContextTenancy tc, IDirectoryClientClientContracts directory, PasswordService passwords, PasswordPolicyValidatorServices validator, PasswordEmailService emails, IAssertionIssuerSecurity assertions) : ICommandHandlerCqrs<RegisterCommandPasswordSignIn, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(RegisterCommandPasswordSignIn command, CancellationToken ct)
    {
        var req = command.Req;
        var tenant = tc.Require();
        var policy = tenant.Registration;
        if (!policy.SelfRegistrationEnabled) return OutcomeCqrs.Problem(403, "registration_disabled", "Self-registration is not enabled for this organisation.");
        if (!req.AcceptTerms) return OutcomeCqrs.Problem(400, "terms_required", "You must accept the terms and privacy policy.");

        var address = (req.Email ?? string.Empty).Trim();
        var at = address.LastIndexOf('@');
        if (at <= 0 || at == address.Length - 1) return OutcomeCqrs.Problem(400, "invalid_email", "Enter a valid e-mail address.");
        var domain = address[(at + 1)..];
        if (policy.AllowedEmailDomains.Count > 0 && !policy.AllowedEmailDomains.Any(d => string.Equals(d.Trim().TrimStart('@'), domain, StringComparison.OrdinalIgnoreCase)))
            return OutcomeCqrs.Problem(403, "domain_not_allowed", "Registration is restricted to approved e-mail domains.");

        await validator.ValidateAsync(req.Password, tenant.PasswordPolicy, address, address, ct);

        UserDtoContracts user;
        try
        {
            user = await directory.CreateUserAsync(new CreateUserRequestContracts(
                address,
                DisplayName: string.IsNullOrWhiteSpace(req.DisplayName) ? null : req.DisplayName.Trim(),
                EmailConfirmed: !policy.RequireEmailConfirmation,
                TermsAccepted: true,
                PrivacyPolicyVersion: policy.PrivacyPolicyVersion), ct);
        }
        catch (RemoteServiceExceptionDomain ex) when (ex.StatusCode == 409)
        {
            return OutcomeCqrs.Ok(new RegisterResponseContracts("confirmation_required", null)); // do not disclose existing accounts
        }

        await passwords.SetAsync(user, req.Password, tenant, ct);
        if (policy.RequireEmailConfirmation)
        {
            await emails.SendConfirmationAsync(user, tenant, ct, req.Locale);
            return OutcomeCqrs.Ok(new RegisterResponseContracts("confirmation_required", null));
        }
        return OutcomeCqrs.Ok(new RegisterResponseContracts("ok", assertions.Issue(user.Id, user.TenantId, ["pwd"], AssertionStageSecurity.First)));
    }
}
