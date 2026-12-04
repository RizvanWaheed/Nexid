using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.OAuth.Application.Abstractions;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Auth.SharedKernel;

namespace Nexid.Protocol.OAuth.Application.Services;

/// <summary>
/// Re-evaluates a stored grant when it is redeemed: the client must still be enabled, the session alive (refresh), and the
/// app policy (status, MFA, assignment) still satisfied — so revocations and policy changes apply at the next refresh.
/// </summary>
public sealed class GrantEvaluatorServices(IOAuthDbContextAbstractions db, IAppRegistryClientClientContracts apps, ISessionClientClientContracts sessions, ITenantDirectoryTenancy tenants, ITenantContextTenancy tenantContext)
{
    public const string InvalidGrant = "invalid_grant";
    public const string InvalidClient = "invalid_client";

    /// <summary>Resolves the client's tenant and makes it the ambient tenant for downstream calls.</summary>
    public async Task<(Guid ApplicationId, TenantInfoTenancy Tenant)?> EnterClientTenantAsync(string? clientId, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(clientId)) return null;
        var client = await db.Clients.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(c => c.ClientId == clientId, ct);
        if (client is null) return null;
        var tenant = await tenants.GetByIdAsync(client.TenantId, ct);
        if (tenant is not { Status: TenantStatusDomain.Active }) return null;
        tenantContext.Set(tenant);
        return (client.ApplicationId, tenant);
    }

    public async Task<GrantResultContracts> EvaluateAsync(GrantContextContracts grant, CancellationToken ct)
    {
        if (await EnterClientTenantAsync(grant.ClientId, ct) is not { } client) return GrantResultContracts.Fail(InvalidClient, "The application is not available.");
        if (grant.IsRefresh && Guid.TryParse(grant.SessionId, out var sid) && !await sessions.IsActiveAsync(sid, ct))
            return GrantResultContracts.Fail(InvalidGrant, "The sign-in session has ended.");

        var decision = await apps.DecideAsync(client.ApplicationId, new AppPolicyRequestContracts(grant.UserId, grant.Amr, grant.Scopes, false), ct);
        return decision.IsAllowed ? new GrantResultContracts(decision, null, null) : GrantResultContracts.Fail(InvalidGrant, decision.Reason switch
        {
            "account_inactive" => "The account is no longer active.",
            "not_assigned" => "You are no longer assigned to this application.",
            "mfa_required" => "This application now requires multi-factor authentication; sign in again.",
            _ => "The grant is no longer valid.",
        });
    }

    public async Task<bool> IsClientEnabledAsync(Guid applicationId, CancellationToken ct) => (await apps.GetAsync(applicationId, ct))?.Enabled == true;
}
