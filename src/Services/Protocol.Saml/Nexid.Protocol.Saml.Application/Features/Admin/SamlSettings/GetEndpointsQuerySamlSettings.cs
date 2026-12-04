using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Saml.Application.Contracts;

namespace Nexid.Protocol.Saml.Application.Features.Admin.SamlSettings;

/// <summary>GET <c>/api/admin/saml/endpoints</c>: Get Nexid SAML endpoints and metadata URLs.</summary>
public sealed record GetEndpointsQuerySamlSettings : IQueryCqrs<IdpEndpointsViewContracts>;
