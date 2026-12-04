using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;
using Nexid.Auth.Tenancy;
using Nexid.Auth.SharedKernel;

namespace Nexid.Protocol.Oidc.Application.Services;

/// <summary>UserInfo endpoint (OIDC Core §5.3): current claims for the token's subject, released by the same policy as the ID token.</summary>
public sealed class UserInfoInteractorServices(IAppRegistryClientClientContracts apps, ITenantDirectoryTenancy tenants, ITenantContextTenancy tenantContext)
{
    public async Task<IReadOnlyDictionary<string, object>?> GetAsync(Guid userId, Guid tenantId, string? clientId, IReadOnlyList<string> amr,
        IReadOnlyList<string> scopes, CancellationToken ct)
    {
        if (await tenants.GetByIdAsync(tenantId, ct) is not { Status: TenantStatusDomain.Active } tenant || string.IsNullOrEmpty(clientId)) return null;
        tenantContext.Set(tenant);
        var app = await apps.GetByProtocolKeyAsync(AppProtocolDomain.Oidc, clientId, ct);
        if (app is null || app.TenantId != tenant.Id) return null;

        var decision = await apps.DecideAsync(app.Id, new AppPolicyRequestContracts(userId, amr, scopes, false), ct);
        if (!decision.IsAllowed) return null;
        return decision.Claims.Where(c => c.IdToken)
            .ToDictionary(c => c.Type, c => c.Values.Count == 1 && c.Type != "role" && c.Type != "groups" ? (object)c.Values[0] : c.Values);
    }
}
