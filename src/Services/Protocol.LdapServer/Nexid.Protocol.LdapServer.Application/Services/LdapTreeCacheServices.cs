using Microsoft.Extensions.Caching.Memory;
using Nexid.Auth.Clients;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.LdapServer.Application.Contracts;
using Nexid.Protocol.LdapServer.Domain;

namespace Nexid.Protocol.LdapServer.Application.Services;

/// <summary>
/// Per-application subtree, refreshed from the Directory service every few seconds (configurable). LDAP clients search
/// repeatedly; serving from memory keeps searches O(entries) without hitting the Directory database per request.
/// </summary>
public sealed class LdapTreeCacheServices(IMemoryCache cache, IDirectoryClientClientContracts directory, IAppRegistryClientClientContracts apps, LdapDit dit, LdapServerSettingsContracts settings)
{
    public async Task<LdapTreeContracts> GetAsync(TenantInfoTenancy tenant, LdapApplicationConfig config, CancellationToken ct) =>
        (await cache.GetOrCreateAsync(("ldap-tree", tenant.Id, config.ApplicationId, config.Organization, string.Join(',', config.ReleasedAttributes)), async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(settings.CacheSeconds);
            // Applications that require assignment only see assigned users.
            var app = await apps.GetAsync(config.ApplicationId, ct);
            var view = await directory.GetDirectoryViewAsync(config.ApplicationId, assignedOnly: app?.RequireAssignment ?? true, ct);
            return LdapTreeBuilderServices.Build(dit, tenant, config, view);
        }))!;
}
