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

/// <summary>Handles <see cref="VerifyCommandOtpMfa"/> (POST <c>/api/auth/otp/mfa/verify</c>: Second factor: verify an e-mail or SMS code.)</summary>
public sealed class VerifyCommandHandlerOtpMfa(ITenantContextTenancy tc, IPendingTokenServiceSecurity pending, IOtpDbContextAbstractions db, OtpChallengeService challenges, IAssertionIssuerSecurity assertions, IAuditPublisherAuditing audit, TimeProvider time) : ICommandHandlerCqrs<VerifyCommandOtpMfa, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(VerifyCommandOtpMfa command, CancellationToken ct)
    {
        var req = command.Req;
        var p = await pending.RequireAsync(req.PendingToken, tc.TenantId);
        var challenge = await challenges.VerifyCodeAsync(req.ChallengeId, req.Code, OtpPurpose.Mfa, ct);
        if (challenge is null || challenge.UserId != p.UserId || challenge.PendingId != p.PendingId)
        {
            await audit.RecordAsync(new AuditEntryAuditing("user.mfa.failed", AuditOutcomeDomain.Failure)
            {
                TenantId = p.TenantId, ActorType = "user", ActorId = p.UserId.ToString(), TargetType = "user", TargetId = p.UserId.ToString(), Data = new { method = "otp" },
            }, ct);
            return OutcomeCqrs.Problem(400, "invalid_code", "That code is not valid or has expired.");
        }
        var factor = await db.Factors.FirstOrDefaultAsync(f => f.UserId == p.UserId && f.Channel == challenge.Channel, ct);
        if (factor is not null)
        {
            factor.LastUsedAt = time.GetUtcNow();
            await db.SaveChangesAsync(ct);
        }
        var channel = challenge.Channel == OtpChannel.Sms ? "sms" : "email";
        return OutcomeCqrs.Ok(new AssertionResponseContracts(assertions.Issue(p.UserId, p.TenantId, ["otp", channel], AssertionStageSecurity.Second, p.PendingId)));
    }
}
