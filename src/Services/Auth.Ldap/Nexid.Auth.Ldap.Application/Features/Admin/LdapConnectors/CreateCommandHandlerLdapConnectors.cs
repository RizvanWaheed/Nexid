using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Ldap.Application.Abstractions;
using Nexid.Auth.Ldap.Domain;
using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;
using Nexid.Auth.SharedKernel;
using static Nexid.Auth.Ldap.Application.Features.Admin.AdminLdapSupportAdmin;

namespace Nexid.Auth.Ldap.Application.Features.Admin.LdapConnectors;

/// <summary>Handles <see cref="CreateCommandLdapConnectors"/> (POST <c>/api/admin/ldap</c>: Create LDAP connector).</summary>
public sealed class CreateCommandHandlerLdapConnectors(ITenantContextTenancy tc, ILdapDbContextAbstractions db, ISecretProtectorSecurity secrets, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<CreateCommandLdapConnectors, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(CreateCommandLdapConnectors command, CancellationToken ct)
    {
        var input = command.Input;
        tc.Require().EnsureFeature(PlanFeatureDomain.LdapConnectors);
        Validate(input);
        var connector = new LdapConnector { Name = input.Name.Trim(), Host = input.Host.Trim(), BindDn = input.BindDn.Trim(), BaseDn = input.BaseDn.Trim() };
        Apply(connector, input, secrets);
        db.Connectors.Add(connector);
        audit.Enqueue(new AuditEntryAuditing("admin.ldap.created") { TargetType = "ldap_connector", TargetId = connector.Id.ToString(), Data = new { connector.Name, connector.Host } });
        await db.SaveChangesAsync(ct);
        return OutcomeCqrs.Created($"/api/admin/ldap/{connector.Id}", new { connector.Id });
    }
}
