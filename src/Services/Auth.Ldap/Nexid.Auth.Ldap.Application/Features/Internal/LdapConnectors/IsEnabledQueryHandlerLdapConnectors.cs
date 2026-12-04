using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.Ldap.Application.Abstractions;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;

namespace Nexid.Auth.Ldap.Application.Features.Internal.LdapConnectors;

/// <summary>Handles <see cref="IsEnabledQueryLdapConnectors"/> (GET <c>/internal/ldap/enabled</c>: Is an LDAP connector enabled).</summary>
public sealed class IsEnabledQueryHandlerLdapConnectors(ITenantContextTenancy tc, [FromKeyedServices(DataSourcesCqrs.Read)] ILdapDbContextAbstractions db) : IQueryHandlerCqrs<IsEnabledQueryLdapConnectors, BoolDtoContracts>
{
    public async Task<BoolDtoContracts> HandleAsync(IsEnabledQueryLdapConnectors query, CancellationToken ct)
    {
        return new BoolDtoContracts(tc.Tenant?.Limits.LdapConnectors == true && await db.Connectors.AnyAsync(c => c.Enabled, ct));
    }
}
