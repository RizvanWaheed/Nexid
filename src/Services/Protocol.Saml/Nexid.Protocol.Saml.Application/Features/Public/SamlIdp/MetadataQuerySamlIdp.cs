using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;

namespace Nexid.Protocol.Saml.Application.Features.Public.SamlIdp;

/// <summary>GET <c>/saml/{tenant}/metadata</c>: IdP metadata.</summary>
public sealed record MetadataQuerySamlIdp(string Tenant) : IQueryCqrs<OutcomeCqrs>;
