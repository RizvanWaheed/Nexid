using System.Text.RegularExpressions;
using Nexid.Common.Cqrs;
using Nexid.Tenant.Application.Features.Common;

namespace Nexid.Tenant.Application.Features.Admin.TenantSettings;

/// <summary>Handles <see cref="UpdateRegistrationCommandTenantSettings"/> (PUT <c>/api/admin/tenant/registration</c>: Update self-registration settings).</summary>
public sealed class UpdateRegistrationCommandHandlerTenantSettings(MutationContextCommon m) : ICommandHandlerCqrs<UpdateRegistrationCommandTenantSettings, OutcomeCqrs>
{
    public Task<OutcomeCqrs> HandleAsync(UpdateRegistrationCommandTenantSettings command, CancellationToken ct)
    {
        var input = command.Input;
        return m.ApplyAsync("admin.tenant.registration_updated", t =>
        {
            input.AllowedEmailDomains = input.AllowedEmailDomains.Select(d => d.Trim().TrimStart('@').ToLowerInvariant()).Where(d => d.Length > 0).Distinct().ToList();
            t.Registration = input;
        }, ct);
    }
}
