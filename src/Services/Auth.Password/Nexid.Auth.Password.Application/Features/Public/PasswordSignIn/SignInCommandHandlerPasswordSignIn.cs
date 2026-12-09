using Nexid.Auth;
using Nexid.Auth.Password.Application.Services;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;
using Nexid.Auth.SharedKernel;
using static Nexid.Auth.Password.Application.Features.Public.PasswordAuthSupportPublic;

namespace Nexid.Auth.Password.Application.Features.Public.PasswordSignIn;

/// <summary>Handles <see cref="SignInCommandPasswordSignIn"/> (POST <c>/api/auth/password/verify</c>: Sign in with password).</summary>
public sealed class SignInCommandHandlerPasswordSignIn(ITenantContextTenancy tc, IDirectoryClientClientContracts directory, ILdapClientClientContracts ldap, IInternalJsonClientClientContracts internalApi, PasswordService passwords, IAssertionIssuerSecurity assertions, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<SignInCommandPasswordSignIn, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(SignInCommandPasswordSignIn command, CancellationToken ct)
    {
        var req = command.Req;
        var tenant = tc.Require();
        var login = req.Username?.Trim() ?? string.Empty;
        if (login.Length == 0 || string.IsNullOrEmpty(req.Password)) return InvalidCredentials();

        var user = await directory.LookupAsync(login, ct);
        if (user is null || user.Source == IdentitySourceDomain.Ldap)
        {
            // Directory-backed identities (and unknown names, for JIT provisioning) are verified by the LDAP service.
            if (tenant.Limits.LdapConnectors && await ldap.AuthenticateAsync(login, req.Password, ct) is { } ldapAssertion)
                return OutcomeCqrs.Ok(new AssertionResponseContracts(ldapAssertion));
            if (user is null) passwords.EqualiseTiming(req.Password);
            await Failed(audit, user, login, user is null ? "unknown_user" : "directory_rejected", ct);
            return InvalidCredentials();
        }

        if (user.Status != UserStatusDomain.Active)
        {
            passwords.EqualiseTiming(req.Password);
            await Failed(audit, user, login, $"status_{user.Status}".ToLowerInvariant(), ct);
            return InvalidCredentials();
        }

        switch (await passwords.VerifyAsync(user.Id, req.Password, tenant.PasswordPolicy, ct))
        {
            case PasswordCheckServices.LockedOut:
                await Failed(audit, user, login, "locked_out", ct);
                return OutcomeCqrs.Problem(423, "locked_out", "Too many failed attempts. Try again later or reset your password.");
            case PasswordCheckServices.Invalid or PasswordCheckServices.NoPassword:
                await Failed(audit, user, login, "bad_password", ct);
                return InvalidCredentials();
        }

        // Home-realm discovery: users of an "SSO only" e-mail domain sign in at their company's identity provider. Checked
        // after the password so it reveals nothing to someone without it; administrators keep password sign-in (break-glass).
        if (user.AdminRole == AdminRoleDomain.None && user.Email is { } email
            && await internalApi.GetAsync(ServiceNames.Tenant, $"internal/domain-routes/match?email={Uri.EscapeDataString(email)}", ct) is
                { ValueKind: System.Text.Json.JsonValueKind.Object } route
            && route.TryGetProperty("forceSso", out var force) && force.GetBoolean())
        {
            await Failed(audit, user, login, "sso_required", ct);
            return OutcomeCqrs.Problem(403, "sso_required", "Sign in with your organisation's identity provider.");
        }

        if (tenant.Registration.RequireEmailConfirmation && !user.EmailConfirmed && user.AdminRole == AdminRoleDomain.None)
            return OutcomeCqrs.Problem(403, "email_not_confirmed", "Confirm your e-mail address before signing in.");

        return OutcomeCqrs.Ok(new AssertionResponseContracts(assertions.Issue(user.Id, user.TenantId, ["pwd"], AssertionStageSecurity.First)));
    }
}
