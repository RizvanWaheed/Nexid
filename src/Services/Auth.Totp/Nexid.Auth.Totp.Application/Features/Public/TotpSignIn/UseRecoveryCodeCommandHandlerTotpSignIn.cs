using Nexid.Auth.Totp.Application.Services;
using Nexid.Auth.Auditing;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;
using static Nexid.Auth.Totp.Application.Features.Public.TotpAuthSupportPublic;

namespace Nexid.Auth.Totp.Application.Features.Public.TotpSignIn;

/// <summary>Handles <see cref="UseRecoveryCodeCommandTotpSignIn"/> (POST <c>/api/auth/totp/recovery</c>: Use a recovery code).</summary>
public sealed class UseRecoveryCodeCommandHandlerTotpSignIn(ITenantContextTenancy tc, IPendingTokenServiceSecurity pending, TotpService totp, IAssertionIssuerSecurity assertions, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<UseRecoveryCodeCommandTotpSignIn, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(UseRecoveryCodeCommandTotpSignIn command, CancellationToken ct)
    {
        var req = command.Req;
        var p = await pending.RequireAsync(req.PendingToken, tc.TenantId);
        if (!await totp.RedeemRecoveryCodeAsync(p.UserId, req.Code, ct))
        {
            await Failed(audit, p, "recovery_code", ct);
            return OutcomeCqrs.Problem(400, "invalid_code", "That recovery code is not valid.");
        }
        var status = await totp.GetStatusAsync(p.UserId, ct);
        await audit.RecordAsync(new AuditEntryAuditing("user.mfa.recovery_code_used")
        {
            TenantId = p.TenantId, ActorType = "user", ActorId = p.UserId.ToString(), TargetType = "user", TargetId = p.UserId.ToString(),
            Data = new { remaining = status.RecoveryCodesLeft },
        }, ct);
        return OutcomeCqrs.Ok(new AssertionResponseContracts(assertions.Issue(p.UserId, p.TenantId, ["otp"], AssertionStageSecurity.Second, p.PendingId)));
    }
}
