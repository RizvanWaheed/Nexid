using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Application.Services;

namespace Nexid.Protocol.Saml.Application.Features.Public.SamlIdp;

/// <summary>Handles <see cref="MetadataQuerySamlIdp"/> (GET <c>/saml/{tenant}/metadata</c>: IdP metadata).</summary>
public sealed class MetadataQueryHandlerSamlIdp(ITenantDirectoryTenancy tenants, ITenantContextTenancy tc, IOptions<NexidOptions> options, SamlMetadataService metadata) : IQueryHandlerCqrs<MetadataQuerySamlIdp, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(MetadataQuerySamlIdp query, CancellationToken ct)
    {
        var tenant = query.Tenant;
        var t = await TenantResolutionTenancy.ResolveActiveAsync(tenant, tenants, tc, ct);
        return OutcomeCqrs.Content(await metadata.IdentityProviderAsync(t, SamlUrlsContracts.For(options.Value.PublicOriginUri, t.Slug), ct), "application/samlmetadata+xml");
    }
}
