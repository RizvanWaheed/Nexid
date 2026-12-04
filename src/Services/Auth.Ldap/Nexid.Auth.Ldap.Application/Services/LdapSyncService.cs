using Microsoft.Extensions.Logging;
using Nexid.Auth.Ldap.Application.Abstractions;
using Nexid.Auth.Ldap.Domain;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;
using Nexid.Auth.SharedKernel;

namespace Nexid.Auth.Ldap.Application.Services;

/// <summary>Reads every identity from the directory and pushes it to the Directory service (joiners, movers, leavers).</summary>
public sealed class LdapSyncService(ILdapDbContextAbstractions db, ILdapDirectoryClientAbstractions directoryClient, IDirectoryClientClientContracts directory, IAuditPublisherAuditing audit,
    TimeProvider time, ILogger<LdapSyncService> logger)
{
    public async Task<DirectorySyncResultContracts?> SyncAsync(LdapConnector connector, CancellationToken ct)
    {
        DirectorySyncResultContracts? result = null;
        try
        {
            var records = await directoryClient.ReadAllUsersAsync(connector, ct);
            result = await directory.SyncAsync(new DirectorySyncBatchContracts(connector.Id, connector.Name, records.Select(r => r.ToSyncRecord()).ToList(),
                FullSync: true, DeprovisionMissing: connector.DeprovisionMissing && records.Count > 0, SyncGroups: connector.SyncGroups, AllowCreate: true), ct);
            connector.LastSyncSucceeded = true;
            connector.ProvisionedUsers = result.UserIdsByUniqueId.Count;
            connector.LastSyncMessage = $"Seen {result.Seen}, created {result.Created}, updated {result.Updated}, disabled {result.Disabled}, deprovisioned {result.Deprovisioned}, skipped {result.Skipped}.";
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "LDAP sync failed for connector {Connector}", connector.Name);
            connector.LastSyncSucceeded = false;
            connector.LastSyncMessage = ex.Message.Length > 1000 ? ex.Message[..1000] : ex.Message;
        }

        connector.LastSyncAt = time.GetUtcNow();
        audit.Enqueue(new AuditEntryAuditing("connector.ldap.synced", connector.LastSyncSucceeded == true ? AuditOutcomeDomain.Success : AuditOutcomeDomain.Failure)
        {
            ActorType = "system", TargetType = "ldap_connector", TargetId = connector.Id.ToString(), Data = new { message = connector.LastSyncMessage },
        });
        await db.SaveChangesAsync(ct);
        return result;
    }
}
