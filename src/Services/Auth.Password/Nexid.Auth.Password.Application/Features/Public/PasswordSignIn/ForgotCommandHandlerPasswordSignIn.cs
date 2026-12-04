using Nexid.Auth.Password.Application.Services;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Auth.SharedKernel;

namespace Nexid.Auth.Password.Application.Features.Public.PasswordSignIn;

/// <summary>Handles <see cref="ForgotCommandPasswordSignIn"/> (POST <c>/api/auth/password/forgot</c>: Request a password reset e-mail).</summary>
public sealed class ForgotCommandHandlerPasswordSignIn(ITenantContextTenancy tc, IDirectoryClientClientContracts directory, PasswordEmailService emails, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<ForgotCommandPasswordSignIn, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(ForgotCommandPasswordSignIn command, CancellationToken ct)
    {
        var req = command.Req;
        var tenant = tc.Require();
        var user = await directory.LookupAsync((req.Email ?? string.Empty).Trim(), ct);
        if (user is { Status: UserStatusDomain.Active, Source: not IdentitySourceDomain.Ldap, Email: not null })
        {
            await emails.SendResetAsync(user, tenant, ct, req.Locale);
            await audit.RecordAsync(new AuditEntryAuditing("user.password.reset_requested") { TargetType = "user", TargetId = user.Id.ToString() }, ct);
        }
        return OutcomeCqrs.Accepted(value: new { status = "sent_if_exists" });
    }
}
