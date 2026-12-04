using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Application.Services;

namespace Nexid.Protocol.Saml.Application.Features.Public.SamlSp;

/// <summary>Handles <see cref="MetadataQuerySamlSp"/> (GET <c>/saml/{tenant}/sp/metadata</c>: SP metadata (Nexid as service provider)).</summary>
public sealed class MetadataQueryHandlerSamlSp(ITenantDirectoryTenancy tenants, ITenantContextTenancy tc, IOptions<NexidOptions> options, SamlMetadataService metadata) : IQueryHandlerCqrs<MetadataQuerySamlSp, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(MetadataQuerySamlSp query, CancellationToken ct)
    {
        var tenant = query.Tenant;
        var t = await TenantResolutionTenancy.ResolveActiveAsync(tenant, tenants, tc, ct);
        return OutcomeCqrs.Content(await metadata.ServiceProviderAsync(t, SamlUrlsContracts.For(options.Value.PublicOriginUri, t.Slug), ct), "application/samlmetadata+xml");
    }
}
