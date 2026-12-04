using System.Text.RegularExpressions;
using Nexid.Common.Cqrs;
using Nexid.Auth.SharedKernel;
using Nexid.Tenant.Application.Features.Common;
using Nexid.Common.SharedKernel;

namespace Nexid.Tenant.Application.Features.Admin.TenantSettings;

/// <summary>Handles <see cref="UpdateSessionPolicyCommandTenantSettings"/> (PUT <c>/api/admin/tenant/session-policy</c>: Update session policy).</summary>
public sealed class UpdateSessionPolicyCommandHandlerTenantSettings(MutationContextCommon m) : ICommandHandlerCqrs<UpdateSessionPolicyCommandTenantSettings, OutcomeCqrs>
{
    public Task<OutcomeCqrs> HandleAsync(UpdateSessionPolicyCommandTenantSettings command, CancellationToken ct)
    {
        var input = command.Input;
        return m.ApplyAsync("admin.tenant.session_policy_updated", t =>
        {
            if (input.IdleTimeoutMinutes is < 5 or > 43200) throw new DomainValidationExceptionDomain("Idle timeout must be 5 minutes – 30 days.");
            if (input.AbsoluteLifetimeHours is < 1 or > 720) throw new DomainValidationExceptionDomain("Absolute lifetime must be 1 – 720 hours.");
            if (input.RememberMeDays is < 1 or > 365) throw new DomainValidationExceptionDomain("Remember-me must be 1 – 365 days.");
            if (input.MaxSessionsPerUser is < 1 or > 500) throw new DomainValidationExceptionDomain("Max sessions must be 1 – 500.");
            t.SessionPolicy = input;
        }, ct);
    }
}
