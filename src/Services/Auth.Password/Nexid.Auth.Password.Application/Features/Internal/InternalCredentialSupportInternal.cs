using Nexid.Auth.Auditing;
using Nexid.Auth.Contracts;
using Nexid.Auth.Security;
using Nexid.Auth.SharedKernel;

namespace Nexid.Auth.Password.Application.Features.Internal;

/// <summary>
/// Password verification for protocol services that cannot run the browser sign-in (RADIUS, LDAP simple bind).
/// Same lockout, status and LDAP delegation rules as the hosted login; the caller enforces app policy and MFA.
/// </summary>
public static class InternalCredentialSupportInternal
{
    public static CredentialCheckResultContracts Invalid() => new("invalid", null, []);

    public static async Task<CredentialCheckResultContracts> Fail(IAuditPublisherAuditing audit, ICurrentUserSecurity caller, string login, Guid userId, string outcome, CancellationToken ct)
    {
        await Failed(audit, caller, login, userId, outcome, ct);
        return new CredentialCheckResultContracts(outcome, null, []);
    }

    public static Task Failed(IAuditPublisherAuditing audit, ICurrentUserSecurity caller, string login, Guid? userId, string reason, CancellationToken ct) =>
        audit.RecordAsync(new AuditEntryAuditing("user.login.failed", AuditOutcomeDomain.Failure)
        {
            ActorType = "service", ActorId = caller.CallingService, TargetType = "user", TargetId = userId?.ToString(),
            Data = new { login, reason, channel = caller.CallingService },
        }, ct);
}
