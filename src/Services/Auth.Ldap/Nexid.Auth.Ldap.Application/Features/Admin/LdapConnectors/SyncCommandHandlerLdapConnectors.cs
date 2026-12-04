using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Ldap.Application.Abstractions;
using Nexid.Auth.Ldap.Application.Services;
using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Ldap.Application.Features.Admin.LdapConnectors;

/// <summary>Handles <see cref="SyncCommandLdapConnectors"/> (POST <c>/api/admin/ldap/{id:guid}/sync</c>: Synchronise now).</summary>
public sealed class SyncCommandHandlerLdapConnectors(ITenantContextTenancy tc, ILdapDbContextAbstractions db, LdapSyncService sync) : ICommandHandlerCqrs<SyncCommandLdapConnectors, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(SyncCommandLdapConnectors command, CancellationToken ct)
    {
        var id = command.Id;
        tc.Require().EnsureFeature(PlanFeatureDomain.LdapConnectors);
        var connector = await db.Connectors.FirstOrDefaultAsync(c => c.Id == id, ct) ?? throw new NotFoundExceptionDomain("LDAP connector");
        var result = await sync.SyncAsync(connector, ct);
        return result is null
            ? OutcomeCqrs.Problem(502, "sync_failed", connector.LastSyncMessage ?? "Synchronisation failed.")
            : OutcomeCqrs.Ok(result);
    }
}
