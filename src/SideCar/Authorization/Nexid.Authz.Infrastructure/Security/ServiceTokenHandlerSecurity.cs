using System.Net.Http.Headers;
using Nexid.Authz.Tenancy;

namespace Nexid.Authz.Security;

/// <summary>Adds the internal token and the current tenant to calls between Authz services.</summary>
public sealed class ServiceTokenHandlerSecurity(InternalTokenServiceSecurity tokens) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokens.Token());
        if (AmbientTenantTenancy.Current is Guid tenant && !request.Headers.Contains(AuthzClaimsSecurity.TenantHeader))
            request.Headers.Add(AuthzClaimsSecurity.TenantHeader, tenant.ToString());
        return base.SendAsync(request, ct);
    }
}
