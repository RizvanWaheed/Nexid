using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;

namespace Nexid.Protocol.Saml.Application.Features.Public.SamlSp;

/// <summary>GET <c>/saml/{tenant}/sp/metadata</c>: SP metadata (Nexid as service provider).</summary>
public sealed record MetadataQuerySamlSp(string Tenant) : IQueryCqrs<OutcomeCqrs>;
