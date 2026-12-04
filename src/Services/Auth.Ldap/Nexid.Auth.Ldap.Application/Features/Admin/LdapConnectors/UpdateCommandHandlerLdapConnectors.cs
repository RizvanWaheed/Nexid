using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Ldap.Application.Abstractions;
using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;
using static Nexid.Auth.Ldap.Application.Features.Admin.AdminLdapSupportAdmin;

namespace Nexid.Auth.Ldap.Application.Features.Admin.LdapConnectors;

/// <summary>Handles <see cref="UpdateCommandLdapConnectors"/> (PUT <c>/api/admin/ldap/{id:guid}</c>: Update LDAP connector).</summary>
public sealed class UpdateCommandHandlerLdapConnectors(ITenantContextTenancy tc, ILdapDbContextAbstractions db, ISecretProtectorSecurity secrets, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<UpdateCommandLdapConnectors, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(UpdateCommandLdapConnectors command, CancellationToken ct)
    {
        var id = command.Id;
        var input = command.Input;
        tc.Require().EnsureFeature(PlanFeatureDomain.LdapConnectors);
        Validate(input);
        var connector = await db.Connectors.FirstOrDefaultAsync(c => c.Id == id, ct) ?? throw new NotFoundExceptionDomain("LDAP connector");
        connector.Name = input.Name.Trim();
        connector.Host = input.Host.Trim();
        connector.BindDn = input.BindDn.Trim();
        connector.BaseDn = input.BaseDn.Trim();
        Apply(connector, input, secrets);
        audit.Enqueue(new AuditEntryAuditing("admin.ldap.updated") { TargetType = "ldap_connector", TargetId = id.ToString() });
        await db.SaveChangesAsync(ct);
        return OutcomeCqrs.NoContent();
    }
}
