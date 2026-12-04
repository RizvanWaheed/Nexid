using System.Text.RegularExpressions;
using Nexid.Common.Cqrs;
using Nexid.Auth.SharedKernel;
using Nexid.Tenant.Application.Features.Common;
using Nexid.Common.SharedKernel;

namespace Nexid.Tenant.Application.Features.Admin.TenantSettings;

/// <summary>Handles <see cref="UpdatePasswordPolicyCommandTenantSettings"/> (PUT <c>/api/admin/tenant/password-policy</c>: Update password policy).</summary>
public sealed class UpdatePasswordPolicyCommandHandlerTenantSettings(MutationContextCommon m) : ICommandHandlerCqrs<UpdatePasswordPolicyCommandTenantSettings, OutcomeCqrs>
{
    public Task<OutcomeCqrs> HandleAsync(UpdatePasswordPolicyCommandTenantSettings command, CancellationToken ct)
    {
        var input = command.Input;
        return m.ApplyAsync("admin.tenant.password_policy_updated", t =>
        {
            if (input.MinLength is < 8 or > 128) throw new DomainValidationExceptionDomain("Minimum length must be between 8 and 128 (NIST SP 800-63B).");
            if (input.MaxFailedAttempts is < 3 or > 100) throw new DomainValidationExceptionDomain("Lockout threshold must be between 3 and 100.");
            if (input.LockoutMinutes is < 1 or > 1440) throw new DomainValidationExceptionDomain("Lockout duration must be between 1 and 1440 minutes.");
            if (input.HibpMinBreachCount < 1) throw new DomainValidationExceptionDomain("Breach threshold must be at least 1.");
            t.PasswordPolicy = input;
        }, ct);
    }
}
