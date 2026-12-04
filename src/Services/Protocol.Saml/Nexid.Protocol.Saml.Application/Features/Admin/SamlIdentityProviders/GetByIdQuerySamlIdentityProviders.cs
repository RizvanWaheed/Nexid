using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Saml.Application.Contracts;

namespace Nexid.Protocol.Saml.Application.Features.Admin.SamlIdentityProviders;

/// <summary>GET <c>/api/admin/saml/identity-providers/{id:guid}</c>: Get identity provider.</summary>
public sealed record GetByIdQuerySamlIdentityProviders(Guid Id) : IQueryCqrs<IdentityProviderViewContracts>;
