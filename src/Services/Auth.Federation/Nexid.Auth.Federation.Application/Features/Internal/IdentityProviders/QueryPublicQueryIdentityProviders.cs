using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Federation.Application.Features.Internal.IdentityProviders;

/// <summary>GET <c>/internal/identity-providers/public</c>: List identity providers shown on the login page.</summary>
public sealed record QueryPublicQueryIdentityProviders : IQueryCqrs<IEnumerable<PublicProviderDtoContracts>>;
