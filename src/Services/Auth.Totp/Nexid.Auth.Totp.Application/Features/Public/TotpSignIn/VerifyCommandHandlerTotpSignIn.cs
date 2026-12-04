using Nexid.Auth.Totp.Application.Services;
using Nexid.Auth.Auditing;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;
using static Nexid.Auth.Totp.Application.Features.Public.TotpAuthSupportPublic;

namespace Nexid.Auth.Totp.Application.Features.Public.TotpSignIn;

/// <summary>Handles <see cref="VerifyCommandTotpSignIn"/> (POST <c>/api/auth/totp/verify</c>: Verify authenticator code).</summary>
public sealed class VerifyCommandHandlerTotpSignIn(ITenantContextTenancy tc, IPendingTokenServiceSecurity pending, TotpService totp, IAssertionIssuerSecurity assertions, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<VerifyCommandTotpSignIn, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(VerifyCommandTotpSignIn command, CancellationToken ct)
    {
        var req = command.Req;
        var p = await pending.RequireAsync(req.PendingToken, tc.TenantId);
        if (!await totp.VerifyAsync(p.UserId, req.Code, ct))
        {
            await Failed(audit, p, "totp", ct);
            return OutcomeCqrs.Problem(400, "invalid_code", "That code is not valid.");
        }
        return OutcomeCqrs.Ok(new AssertionResponseContracts(assertions.Issue(p.UserId, p.TenantId, ["otp"], AssertionStageSecurity.Second, p.PendingId)));
    }
}
