using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Tenant.Application.Abstractions;

namespace Nexid.Tenant.Application.Features.Admin.TenantSettings;

/// <summary>Handles <see cref="UpdateAuthorizationProfileCommandTenantSettings"/>; the change is audited here with the administrator as actor.</summary>
public sealed class UpdateAuthorizationProfileCommandHandlerTenantSettings(ITenantContextTenancy tc, IAuthorizationProfilesAbstractions profiles, IAuditPublisherAuditing audit)
    : ICommandHandlerCqrs<UpdateAuthorizationProfileCommandTenantSettings, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(UpdateAuthorizationProfileCommandTenantSettings command, CancellationToken ct)
    {
        var tenant = tc.Require().Id;
        var view = await profiles.PutAsync(tenant, command.Input, ct);
        await audit.RecordAsync(new AuditEntryAuditing("admin.tenant.authorization_profile_updated")
        {
            TargetType = "tenant", TargetId = tenant.ToString(),
            Data = new { view.EnabledModels, view.Delivery, view.Content, view.Attributes, view.AllTokens, view.Version },
        }, ct);
        return OutcomeCqrs.Ok(view);
    }
}
