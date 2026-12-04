using System.Text;
using System.Text.Encodings.Web;
using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;

namespace Nexid.Protocol.WsFederation.Application.Features.Public.WsFederationProtocol;

/// <summary>GET <c>/wsfed/{tenant}/FederationMetadata/2007-06/FederationMetadata.xml</c>: Federation metadata.</summary>
public sealed record MetadataQueryWsFederationProtocol(string Tenant) : IQueryCqrs<OutcomeCqrs>;
