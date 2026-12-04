using Nexid.Auth.Password.Application.Services;
using Nexid.Auth.Password.Domain;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Tenancy;
using Nexid.Auth.SharedKernel;

namespace Nexid.Auth.Password.Application.Features.Public.PasswordSignIn;

/// <summary>Handles <see cref="ResetCommandPasswordSignIn"/> (POST <c>/api/auth/password/reset</c>: Reset password with a token).</summary>
public sealed class ResetCommandHandlerPasswordSignIn(ITenantContextTenancy tc, IDirectoryClientClientContracts directory, VerificationTokenService tokens, PasswordService passwords, IEventPublisherMessaging events, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<ResetCommandPasswordSignIn, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(ResetCommandPasswordSignIn command, CancellationToken ct)
    {
        var req = command.Req;
        var tenant = tc.Require();
        var user = await directory.GetUserAsync(req.UserId, ct);
        if (user is null || user.Source == IdentitySourceDomain.Ldap || !await tokens.ConsumeAsync(req.UserId, TokenPurpose.PasswordReset, req.Token, ct))
            return OutcomeCqrs.Problem(400, "invalid_token", "The reset link is invalid or expired.");

        await passwords.SetAsync(user, req.Password ?? string.Empty, tenant, ct);
        if (!user.EmailConfirmed) await directory.ConfirmEmailAsync(user.Id, ct); // inbox ownership was just proven
        events.Enqueue(new PasswordChangedEvents(user.Id, null));
        await audit.RecordAsync(new AuditEntryAuditing("user.password.reset") { TargetType = "user", TargetId = user.Id.ToString() }, ct);
        return OutcomeCqrs.Ok(new { status = "ok" });
    }
}
