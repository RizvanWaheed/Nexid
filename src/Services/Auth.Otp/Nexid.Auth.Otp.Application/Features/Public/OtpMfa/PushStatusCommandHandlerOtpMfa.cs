using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;
using Nexid.Auth.Otp.Application.Abstractions;
using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Auth.Otp.Application.Services;
using Nexid.Auth.Otp.Domain;
using Nexid.Auth.Security;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Tenancy;
using Nexid.Common.Cqrs;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Otp.Application.Features.Public.OtpMfa;

/// <summary>Handles <see cref="PushStatusCommandOtpMfa"/> (POST <c>/api/auth/otp/mfa/push/status</c>: Second factor: poll a push approval.)</summary>
public sealed class PushStatusCommandHandlerOtpMfa(ITenantContextTenancy tc, IPendingTokenServiceSecurity pending, PushService push, IAssertionIssuerSecurity assertions) : ICommandHandlerCqrs<PushStatusCommandOtpMfa, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(PushStatusCommandOtpMfa command, CancellationToken ct)
    {
        var p = await pending.RequireAsync(command.Req.PendingToken, tc.TenantId);
        var status = await push.StatusAsync(p, command.Req.ChallengeId, ct);
        var assertion = status == PushChallengeStatus.Approved
            ? assertions.Issue(p.UserId, p.TenantId, ["swk", "push"], AssertionStageSecurity.Second, p.PendingId)
            : null;
        return OutcomeCqrs.Ok(new PushStatusResponseContracts(status.ToString().ToLowerInvariant(), assertion));
    }
}
