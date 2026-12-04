using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Application.Services;

namespace Nexid.Protocol.Saml.Application.Features.Admin.SamlSettings;

/// <summary>Handles <see cref="GetEndpointsQuerySamlSettings"/> (GET <c>/api/admin/saml/endpoints</c>: Get Nexid SAML endpoints and metadata URLs).</summary>
public sealed class GetEndpointsQueryHandlerSamlSettings(ITenantContextTenancy tc, IOptions<NexidOptions> o, ServiceProviderAdminService svc) : IQueryHandlerCqrs<GetEndpointsQuerySamlSettings, IdpEndpointsViewContracts>
{
    public Task<IdpEndpointsViewContracts> HandleAsync(GetEndpointsQuerySamlSettings query, CancellationToken ct)
    {
        return svc.IdpEndpointsAsync(SamlUrlsContracts.For(o.Value.PublicOriginUri, tc.Require().Slug), ct);
    }
}
