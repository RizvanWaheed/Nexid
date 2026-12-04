using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Nexid.Auth.Ldap.Application.Abstractions;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;
using Nexid.Auth.SharedKernel;

namespace Nexid.Auth.Ldap.Application.Services;

/// <summary>LDAP bind authentication with just-in-time provisioning through the Directory service.</summary>
public sealed class LdapAuthenticationService(
    ILdapDbContextAbstractions db,
    ILdapDirectoryClientAbstractions directoryClient,
    IDirectoryClientClientContracts directory,
    IAssertionIssuerSecurity assertions,
    ITenantContextTenancy tenantContext,
    IAuditPublisherAuditing audit,
    ILogger<LdapAuthenticationService> logger)
{
    /// <returns>First-factor assertion or null when no connector accepted the credentials.</returns>
    public async Task<string?> AuthenticateAsync(string login, string password, CancellationToken ct)
    {
        var tenant = tenantContext.Require();
        if (!tenant.Limits.LdapConnectors) return null;

        foreach (var connector in await db.Connectors.Where(c => c.Enabled).OrderBy(c => c.CreatedAt).ToListAsync(ct))
        {
            LdapUserRecordServices? record;
            try
            {
                record = await directoryClient.AuthenticateAsync(connector, login, password, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "LDAP connector {Connector} unavailable during sign-in", connector.Name);
                continue;
            }
            if (record is null) continue;

            var result = await directory.SyncAsync(new DirectorySyncBatchContracts(connector.Id, connector.Name, [record.ToSyncRecord()],
                FullSync: false, DeprovisionMissing: false, SyncGroups: connector.SyncGroups, AllowCreate: connector.JitProvisioning), ct);
            if (!result.UserIdsByUniqueId.TryGetValue(record.UniqueId, out var userId)) return null;

            var user = await directory.GetUserAsync(userId, ct);
            if (user is not { Status: UserStatusDomain.Active }) return null;

            await audit.RecordAsync(new AuditEntryAuditing("connector.ldap.authenticated")
            {
                ActorType = "user", ActorId = userId.ToString(), TargetType = "ldap_connector", TargetId = connector.Id.ToString(),
            }, ct);
            return assertions.Issue(userId, tenant.Id, ["pwd", "ldap"], AssertionStageSecurity.First);
        }
        return null;
    }
}
