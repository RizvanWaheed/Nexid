using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.Ldap.Application.Abstractions;
using Nexid.Auth.Ldap.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Ldap.Application.Features.Admin.LdapConnectors;

/// <summary>Handles <see cref="ListQueryLdapConnectors"/> (GET <c>/api/admin/ldap</c>: List LDAP connectors).</summary>
public sealed class ListQueryHandlerLdapConnectors([FromKeyedServices(DataSourcesCqrs.Read)] ILdapDbContextAbstractions db) : IQueryHandlerCqrs<ListQueryLdapConnectors, List<LdapConnectorViewContracts>>
{
    public async Task<List<LdapConnectorViewContracts>> HandleAsync(ListQueryLdapConnectors query, CancellationToken ct)
    {
        return await db.Connectors.AsNoTracking().OrderBy(c => c.Name)
                .Select(c => new LdapConnectorViewContracts(c.Id, c.Name, c.Host, c.Port, c.UseSsl, c.IsActiveDirectory, c.BindDn, c.BaseDn, c.UserFilter, c.LoginAttribute,
                    c.AttributeMap, c.JitProvisioning, c.SyncGroups, c.DeprovisionMissing, c.SyncIntervalMinutes, c.Enabled, c.LastSyncAt, c.LastSyncSucceeded,
                    c.LastSyncMessage, c.BindPasswordProtected != null, c.ProvisionedUsers))
                .ToListAsync(ct);
    }
}
