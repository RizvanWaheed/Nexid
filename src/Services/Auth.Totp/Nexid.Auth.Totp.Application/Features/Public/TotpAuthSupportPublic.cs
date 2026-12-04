using Nexid.Auth.Auditing;
using Nexid.Auth.Security;
using Nexid.Auth.SharedKernel;

namespace Nexid.Auth.Totp.Application.Features.Public;

/// <summary>Second-factor challenge during sign-in or step-up (requires a pending-MFA handle from the Session service).</summary>
public static class TotpAuthSupportPublic
{
    public static Task Failed(IAuditPublisherAuditing audit, PendingSignInSecurity p, string method, CancellationToken ct) =>
        audit.RecordAsync(new AuditEntryAuditing("user.mfa.failed", AuditOutcomeDomain.Failure)
        {
            TenantId = p.TenantId, ActorType = "user", ActorId = p.UserId.ToString(), TargetType = "user", TargetId = p.UserId.ToString(), Data = new { method },
        }, ct);
}
