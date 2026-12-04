using Nexid.Auth.Password.Application.Services;
using Nexid.Auth.Password.Domain;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;

namespace Nexid.Auth.Password.Application.Features.Public.PasswordSignIn;

/// <summary>Handles <see cref="ConfirmEmailCommandPasswordSignIn"/> (POST <c>/api/auth/password/confirm-email</c>: Confirm e-mail address).</summary>
public sealed class ConfirmEmailCommandHandlerPasswordSignIn(ITenantContextTenancy tc, VerificationTokenService tokens, IDirectoryClientClientContracts directory, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<ConfirmEmailCommandPasswordSignIn, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(ConfirmEmailCommandPasswordSignIn command, CancellationToken ct)
    {
        var req = command.Req;
        tc.Require();
        if (!await tokens.ConsumeAsync(req.UserId, TokenPurpose.EmailConfirmation, req.Token, ct))
            return OutcomeCqrs.Problem(400, "invalid_token", "The confirmation link is invalid or expired.");
        await directory.ConfirmEmailAsync(req.UserId, ct);
        await audit.RecordAsync(new AuditEntryAuditing("user.email.confirmed") { TargetType = "user", TargetId = req.UserId.ToString() }, ct);
        return OutcomeCqrs.Ok(new { status = "ok" });
    }
}
