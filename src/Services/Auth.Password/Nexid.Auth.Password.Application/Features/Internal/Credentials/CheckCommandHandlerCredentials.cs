using Nexid.Auth.Password.Application.Services;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;
using Nexid.Auth.SharedKernel;
using static Nexid.Auth.Password.Application.Features.Internal.InternalCredentialSupportInternal;

namespace Nexid.Auth.Password.Application.Features.Internal.Credentials;

/// <summary>Handles <see cref="CheckCommandCredentials"/> (POST <c>/internal/credentials/check</c>: Check).</summary>
public sealed class CheckCommandHandlerCredentials(ITenantContextTenancy tc, IDirectoryClientClientContracts directory, ILdapClientClientContracts ldap, PasswordService passwords, IAssertionIssuerSecurity assertions, IAuditPublisherAuditing audit, ICurrentUserSecurity caller) : ICommandHandlerCqrs<CheckCommandCredentials, CredentialCheckResultContracts>
{
    public async Task<CredentialCheckResultContracts> HandleAsync(CheckCommandCredentials command, CancellationToken ct)
    {
        var req = command.Req;
        var tenant = tc.Require();
        var login = req.Login?.Trim() ?? string.Empty;
        if (login.Length == 0 || string.IsNullOrEmpty(req.Password)) return Invalid();

        var user = await directory.LookupAsync(login, ct);
        if (user is null || user.Source == IdentitySourceDomain.Ldap)
        {
            if (tenant.Limits.LdapConnectors && await ldap.AuthenticateAsync(login, req.Password, ct) is { } token
                && await assertions.ValidateAsync(token) is { } proof)
                return new CredentialCheckResultContracts("ok", proof.UserId, proof.Amr);
            if (user is null) passwords.EqualiseTiming(req.Password);
            await Failed(audit, caller, login, user?.Id, "invalid", ct);
            return Invalid();
        }
        if (user.Status != UserStatusDomain.Active)
        {
            passwords.EqualiseTiming(req.Password);
            await Failed(audit, caller, login, user.Id, "inactive", ct);
            return new CredentialCheckResultContracts("inactive", null, []);
        }

        return await passwords.VerifyAsync(user.Id, req.Password, tenant.PasswordPolicy, ct) switch
        {
            PasswordCheckServices.Valid => new CredentialCheckResultContracts("ok", user.Id, ["pwd"]),
            PasswordCheckServices.LockedOut => await Fail(audit, caller, login, user.Id, "locked", ct),
            _ => await Fail(audit, caller, login, user.Id, "invalid", ct),
        };
    }
}
