using System.Text;
using System.Text.Encodings.Web;
using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.WsFederation.Application.Abstractions;
using Nexid.Protocol.WsFederation.Application.Contracts;
using Nexid.Protocol.WsFederation.Application.Services;

namespace Nexid.Protocol.WsFederation.Application.Features.Public.WsFederationProtocol;

/// <summary>Handles <see cref="MetadataQueryWsFederationProtocol"/> (GET <c>/wsfed/{tenant}/FederationMetadata/2007-06/FederationMetadata.xml</c>: Federation metadata).</summary>
public sealed class MetadataQueryHandlerWsFederationProtocol(ITenantDirectoryTenancy tenants, ITenantContextTenancy tc, IOptions<NexidOptions> options, WsFedSigningKeyService keys, IWsFedTokenWriterAbstractions writer) : IQueryHandlerCqrs<MetadataQueryWsFederationProtocol, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(MetadataQueryWsFederationProtocol query, CancellationToken ct)
    {
        var tenant = query.Tenant;
        var t = await TenantResolutionTenancy.ResolveActiveAsync(tenant, tenants, tc, ct);
        var urls = WsFedUrlsContracts.For(options.Value.PublicOriginUri, t.Slug);
        var xml = writer.WriteMetadata(urls.Issuer, urls.PassiveEndpoint, await keys.GetPublishedAsync(t, ct), await keys.GetActiveAsync(t, ct));
        return OutcomeCqrs.Content(xml, "application/xml");
    }
}
