using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Saml.Application.Contracts;

namespace Nexid.Protocol.Saml.Application.Features.Admin.SamlIdentityProviders;

/// <summary>GET <c>/api/admin/saml/identity-providers</c>: List identity providers.</summary>
public sealed record ListQuerySamlIdentityProviders : IQueryCqrs<IReadOnlyList<IdentityProviderViewContracts>>;
