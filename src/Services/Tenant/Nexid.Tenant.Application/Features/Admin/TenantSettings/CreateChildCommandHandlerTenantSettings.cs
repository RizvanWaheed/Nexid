using System.Text.RegularExpressions;
using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Tenant.Application.Contracts;
using Nexid.Tenant.Application.Services;

namespace Nexid.Tenant.Application.Features.Admin.TenantSettings;

/// <summary>Handles <see cref="CreateChildCommandTenantSettings"/> (POST <c>/api/admin/tenant/children</c>: Create a child tenant).</summary>
public sealed class CreateChildCommandHandlerTenantSettings(ITenantContextTenancy tc, TenantProvisioningService provisioning, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<CreateChildCommandTenantSettings, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(CreateChildCommandTenantSettings command, CancellationToken ct)
    {
        var input = command.Input;
        var parent = tc.Require();
        var result = await provisioning.ProvisionAsync(new ProvisioningRequestServices(
            input.Name, input.Slug, parent.Plan, parent.Id, input.AdminEmail, null, input.AdminDisplayName, AdminEmailConfirmed: true), "user", ct);
        await audit.RecordAsync(new AuditEntryAuditing("admin.tenant.child_created")
        {
            TargetType = "tenant", TargetId = result.Tenant.Id.ToString(), Data = new { result.Tenant.Slug, admin = input.AdminEmail },
        }, ct);
        return OutcomeCqrs.Created($"/api/admin/tenant/children/{result.Tenant.Id}", new CreatedTenantResponseContracts(result.Tenant.Id, result.Tenant.Slug, result.Tenant.Name));
    }
}
